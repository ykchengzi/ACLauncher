using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ACLauncher.Services;

/// <summary>更新清单（托管在 Cloudflare Pages / Worker 上的 latest.json）。</summary>
public class UpdateInfo
{
    /// <summary>最新版本号，如 "0.99.2"。</summary>
    [JsonPropertyName("version")] public string Version { get; set; } = "";

    /// <summary>更新说明（可换行）。</summary>
    [JsonPropertyName("notes")] public string Notes { get; set; } = "";

    /// <summary>安装包下载地址（.exe）。</summary>
    [JsonPropertyName("url")] public string Url { get; set; } = "";

    /// <summary>安装包 SHA-256（可选；提供则校验）。</summary>
    [JsonPropertyName("sha256")] public string? Sha256 { get; set; }

    /// <summary>是否强制更新（可选）。</summary>
    [JsonPropertyName("mandatory")] public bool Mandatory { get; set; }
}

/// <summary>
/// 在线更新服务：
///   1. 从更新清单地址（Cloudflare Pages/Worker 托管的 latest.json）获取最新版本；
///   2. 与当前程序版本比较，有新版本时返回更新信息；
///   3. 下载安装包并按 SHA-256 校验；
///   4. 静默运行安装器（Inno Setup），安装器会自动关闭旧进程并覆盖，随后启动新版。
/// 清单与安装包均为纯静态文件，无需 Worker 逻辑，免费版 Pages/Worker 即可承载。
/// </summary>
public class UpdateService
{
    public static UpdateService Instance { get; } = new();

    /// <summary>
    /// 更新清单地址（独立仓库 ykchengzi/ACLauncher-Update 的 main 分支）。
    /// 改清单只需提交该仓库，无需重新发版启动器。
    /// </summary>
    public static string ManifestUrl { get; set; } =
        "https://raw.githubusercontent.com/ykchengzi/ACLauncher-Update/refs/heads/main/latest.json";

    /// <summary>
    /// 检查清单用的短超时客户端（清单只有几百字节）。
    /// 下载安装包另建客户端：59 MB 的包用 10 秒超时必然失败。
    /// </summary>
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(10) };

    /// <summary>下载安装包用的客户端：整体超时放宽到 30 分钟，靠取消令牌中止。</summary>
    private static readonly HttpClient DownloadHttp = new(HttpFactory.CreateHandler(TimeSpan.FromSeconds(20)))
    {
        Timeout = TimeSpan.FromMinutes(30),
    };

    /// <summary>
    /// 当前程序版本（读取 exe 文件版本，如 0.99.8）。
    /// 文件版本缺失时退回信息版本 / 程序集版本，避免退化成 0.0.0 导致永远提示有更新。
    /// </summary>
    public string CurrentVersion
    {
        get
        {
            try
            {
                var exe = Path.Combine(AppContext.BaseDirectory, "ACLauncher.exe");
                var info = FileVersionInfo.GetVersionInfo(exe);

                foreach (var candidate in new[] { info.FileVersion, info.ProductVersion })
                {
                    if (!string.IsNullOrWhiteSpace(candidate)) return candidate.Trim();
                }
            }
            catch
            {
                // 读取失败继续走程序集版本
            }

            try
            {
                var asm = typeof(UpdateService).Assembly.GetName().Version;
                if (asm is not null) return asm.ToString();
            }
            catch
            {
                // 忽略
            }

            return "0.0.0";
        }
    }

    /// <summary>检查更新；无新版本或网络失败返回 null（不抛异常）。</summary>
    public async Task<UpdateInfo?> CheckAsync(CancellationToken ct = default)
    {
        try
        {
            using var response = await Http.GetAsync(ManifestUrl, ct);
            if (!response.IsSuccessStatusCode) return null;

            var json = await response.Content.ReadAsStringAsync(ct);
            var info = JsonSerializer.Deserialize<UpdateInfo>(json);
            if (info is null || string.IsNullOrWhiteSpace(info.Version) || string.IsNullOrWhiteSpace(info.Url))
            {
                return null;
            }

            return CompareVersion(info.Version, CurrentVersion) > 0 ? info : null;
        }
        catch (Exception ex)
        {
            LogService.Instance.Log($"检查更新失败：{ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// 下载安装包并运行安装器。返回 false 表示下载或校验失败。
    /// 下载完成后按清单的 SHA-256 校验（清单提供时）。
    /// </summary>
    public async Task<bool> DownloadAndRunAsync(UpdateInfo info,
        IProgress<(long received, long total)>? progress = null,
        CancellationToken ct = default)
    {
        var target = await DownloadAndVerifyAsync(info, progress, ct);
        if (target is null) return false;

        try
        {
            // 静默安装：Inno Setup 会自动关闭运行中的旧进程并覆盖安装
            Process.Start(new ProcessStartInfo
            {
                FileName = target,
                Arguments = "/SILENT /SUPPRESSMSGBOXES /NORESTART /CLOSEAPPLICATIONS",
                UseShellExecute = true,
            });
            return true;
        }
        catch (Exception ex)
        {
            LogService.Instance.Log($"启动更新安装器失败：{ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// 只下载并校验，不启动安装器（用于验证更新链路）。成功返回安装包路径，失败返回 null。
    /// </summary>
    public Task<string?> DownloadVerifyOnlyAsync(UpdateInfo info,
        IProgress<(long received, long total)>? progress = null,
        CancellationToken ct = default)
        => DownloadAndVerifyAsync(info, progress, ct);

    /// <summary>下载安装包到临时目录并校验 SHA-256；成功返回文件路径。</summary>
    private async Task<string?> DownloadAndVerifyAsync(UpdateInfo info,
        IProgress<(long received, long total)>? progress, CancellationToken ct)
    {
        var dir = Path.Combine(Path.GetTempPath(), "ACLauncher-Update");
        Directory.CreateDirectory(dir);
        var fileName = $"ACLauncher-Setup-{info.Version}.exe";
        var target = Path.Combine(dir, fileName);

        try
        {
            // 只用清单里给出的地址，不做任何镜像替换
            using (var request = new HttpRequestMessage(HttpMethod.Get, info.Url))
            {
                request.Headers.UserAgent.ParseAdd("ACLauncher/0.99.5");
                using var response = await DownloadHttp.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
                if (!response.IsSuccessStatusCode)
                {
                    LogService.Instance.Log($"更新包下载失败：HTTP {(int)response.StatusCode}（{info.Url}）");
                    return null;
                }

                var total = response.Content.Headers.ContentLength ?? -1;
                await using var src = await response.Content.ReadAsStreamAsync(ct);
                await using var dst = new FileStream(target, FileMode.Create, FileAccess.Write, FileShare.None);

                var buffer = new byte[81920];
                long received = 0;
                while (true)
                {
                    var read = await src.ReadAsync(buffer, ct);
                    if (read == 0) break;
                    await dst.WriteAsync(buffer.AsMemory(0, read), ct);
                    received += read;
                    progress?.Report((received, total));
                }
                await dst.FlushAsync(ct);
            }

            // SHA-256 校验
            if (!string.IsNullOrWhiteSpace(info.Sha256))
            {
                var actual = await ComputeSha256Async(target);
                if (!string.Equals(actual, info.Sha256.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    LogService.Instance.Log($"更新包校验失败（SHA-256 不匹配）：期望 {info.Sha256}，实际 {actual}");
                    try { File.Delete(target); } catch { }
                    return null;
                }
            }

            return target;
        }
        catch (Exception ex)
        {
            LogService.Instance.Log($"下载更新失败：{ex.Message}");
            return null;
        }
    }

    private static async Task<string> ComputeSha256Async(string path)
    {
        await using var stream = File.OpenRead(path);
        var hash = await SHA256.HashDataAsync(stream);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    /// <summary>
    /// 比较两个版本号：a &gt; b 返回正数，相等返回 0，a &lt; b 返回负数。
    /// 按点分段后逐段做「十进制数值」比较，而不是字符串比较——
    /// 字符串比较会把 26.9 判成大于 26.10（因为 '9' &gt; '1'），
    /// 0.99.9 与 0.99.10 同理。缺失的段按 0 处理（0.99.8 == 0.99.8.0），
    /// 预发布后缀（-beta / +build）不参与比较。
    /// </summary>
    internal static int CompareVersion(string a, string b)
    {
        var x = ParseVersionParts(a);
        var y = ParseVersionParts(b);

        var length = Math.Max(x.Length, y.Length);
        for (var i = 0; i < length; i++)
        {
            var xi = i < x.Length ? x[i] : 0;
            var yi = i < y.Length ? y[i] : 0;
            if (xi != yi) return xi.CompareTo(yi);
        }
        return 0;
    }

    /// <summary>把 "0.99.10-beta" 解析成 [0, 99, 10]；非数字片段按 0 处理。</summary>
    private static long[] ParseVersionParts(string version)
    {
        if (string.IsNullOrWhiteSpace(version)) return new long[] { 0 };

        // 只取主版本部分：遇到 '-'（预发布）或 '+'（构建元数据）即停止
        var main = version.Trim();
        var cut = main.IndexOfAny(new[] { '-', '+' });
        if (cut >= 0) main = main[..cut];

        var segments = main.Split('.');
        var parts = new long[segments.Length];
        for (var i = 0; i < segments.Length; i++)
        {
            var digits = new string(segments[i].TakeWhile(char.IsDigit).ToArray());
            parts[i] = long.TryParse(digits, out var n) ? n : 0;
        }
        return parts;
    }
}
