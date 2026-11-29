"""ACLauncher 图标生成（v3）：输出多尺寸 ICO + 每个尺寸的 PNG。

依据图标设计规范：强轮廓、少元素、多尺寸可读。
- 1024 主画布，四周留白约 6%，符合图标栅格边距
- 橙色圆角方块底（品牌色），垂直渐变做轻微体积
- 奶油色"方块猫"：大轮廓 + 阶梯像素耳 + 两个粗眼点 + 小橙鼻
- 去掉胡须/嘴等小尺寸下会糊的细节
- 右下角两个像素方块呼应 Minecraft

小尺寸单独优化：16 / 24 / 32 像素下渐变、像素方块、鼻子的细节会糊成噪点，
因此这些尺寸改用简化画法（纯色底、去掉右下角装饰、眼睛加粗），保证仍可辨认。

输出：
  Resources/ACLauncher.ico           多尺寸图标（16/20/24/32/40/48/64/128/256）
  Resources/ACLauncher.png           256×256 主图（网页 / 关于页用）
  Resources/Icons/ACLauncher-<N>.png 每个尺寸单独的 PNG
  Resources/ACLauncher-icon-preview.png  各尺寸并排预览
"""

from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent.parent
RES = ROOT / "Resources"
OUT_ICO = RES / "ACLauncher.ico"
OUT_PNG = RES / "ACLauncher.png"
OUT_DIR = RES / "Icons"
OUT_STRIP = RES / "ACLauncher-icon-preview.png"

S = 1024

ORANGE_TOP = (247, 162, 60)
ORANGE_BOTTOM = (191, 90, 12)
ORANGE_FLAT = (231, 126, 34)
CREAM = (255, 247, 236)
INK = (43, 33, 24)
NOSE = (194, 94, 14)
WHITE = (255, 255, 255)
PIXEL = (150, 68, 6)

# Windows 资源管理器 / 任务栏 / 标题栏实际会取用的尺寸
ICO_SIZES = [16, 20, 24, 32, 40, 48, 64, 128, 256]
# 小尺寸改用简化画法的阈值
SIMPLE_BELOW = 48


def lerp(a, b, t):
    return tuple(round(a[i] + (b[i] - a[i]) * t) for i in range(3))


def render_full(size: int) -> Image.Image:
    """完整版：带渐变底、右下角像素方块、高光眼睛。用于 >= 48px。"""
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))

    # 背景：圆角方块 + 垂直渐变
    mask = Image.new("L", (S, S), 0)
    ImageDraw.Draw(mask).rounded_rectangle([40, 40, S - 40, S - 40], radius=200, fill=255)
    grad = Image.new("RGBA", (S, S))
    gd = ImageDraw.Draw(grad)
    for y in range(S):
        gd.line([(0, y), (S, y)], fill=lerp(ORANGE_TOP, ORANGE_BOTTOM, y / S))
    img.paste(grad, (0, 0), mask)

    # 右下角像素方块（低对比，弱化存在感）
    for (x, y, w, h, a) in [(712, 792, 108, 108, 70), (828, 792, 108, 108, 55), (828, 676, 108, 108, 45)]:
        ov = Image.new("RGBA", (S, S), (0, 0, 0, 0))
        ImageDraw.Draw(ov).rounded_rectangle([x, y, x + w, y + h], radius=20, fill=PIXEL + (a,))
        img.alpha_composite(ov)

    d = ImageDraw.Draw(img)

    # 阶梯像素耳（耳根嵌入头部，保证剪影完整）
    d.polygon([(296, 360), (296, 246), (340, 246), (340, 192), (384, 192),
               (384, 160), (436, 160), (436, 360)], fill=CREAM)
    d.polygon([(728, 360), (728, 246), (684, 246), (684, 192), (640, 192),
               (640, 160), (588, 160), (588, 360)], fill=CREAM)

    # 头
    d.rounded_rectangle([220, 300, 804, 812], radius=170, fill=CREAM)

    # 眼睛：粗方块点 + 白色高光
    for cx in (404, 620):
        d.rounded_rectangle([cx - 52, 476, cx + 52, 596], radius=34, fill=INK)
        d.rectangle([cx - 24, 502, cx + 2, 528], fill=WHITE)

    # 鼻子
    d.rounded_rectangle([488, 656, 536, 698], radius=12, fill=NOSE)

    return img.resize((size, size), Image.LANCZOS)


def render_simple(size: int) -> Image.Image:
    """简化版：纯色底、无装饰、五官加粗。用于 < 48px 的小尺寸。

    小尺寸下不留外侧透明边：抗锯齿会把边缘压成半透明，贴到深色任务栏上
    会显出一圈灰晕。因此底板画到画布边缘，只保留圆角本身。
    """
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))

    mask = Image.new("L", (S, S), 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, S, S], radius=176, fill=255)
    img.paste(Image.new("RGBA", (S, S), ORANGE_FLAT + (255,)), (0, 0), mask)

    d = ImageDraw.Draw(img)

    # 耳朵（略微放大，保证 16px 下仍能看出是猫）
    d.polygon([(286, 372), (286, 238), (332, 238), (332, 178), (382, 178),
               (382, 144, ), (444, 144), (444, 372)], fill=CREAM)
    d.polygon([(738, 372), (738, 238), (692, 238), (692, 178), (642, 178),
               (642, 144), (580, 144), (580, 372)], fill=CREAM)

    # 头
    d.rounded_rectangle([210, 296, 814, 820], radius=180, fill=CREAM)

    # 眼睛：放大并去掉高光（高光在小尺寸下会变成脏点）
    for cx in (398, 626):
        d.rounded_rectangle([cx - 62, 462, cx + 62, 604], radius=30, fill=INK)

    # 鼻子：加大
    d.rounded_rectangle([476, 646, 548, 704], radius=16, fill=NOSE)

    return img.resize((size, size), Image.LANCZOS)


def render(size: int) -> Image.Image:
    return render_simple(size) if size < SIMPLE_BELOW else render_full(size)


def main() -> None:
    OUT_DIR.mkdir(parents=True, exist_ok=True)

    # 各尺寸 PNG
    images = {}
    for size in ICO_SIZES:
        im = render(size)
        images[size] = im
        im.save(OUT_DIR / f"ACLauncher-{size}.png", format="PNG")

    # 主图（256）
    images[256].save(OUT_PNG, format="PNG")

    # 多尺寸 ICO：用 1024 母版重新渲染各尺寸，避免 PIL 从 256 放大
    ico_base = render_full(1024)
    ico_base.save(OUT_ICO, format="ICO", sizes=[(s, s) for s in ICO_SIZES])

    # 预览条：各尺寸并排，外加一个 16px 的 8 倍放大便于肉眼检查
    pad = 28
    strip_w = sum(ICO_SIZES) + pad * (len(ICO_SIZES) + 1) + 16 * 8 + pad
    strip_h = 256 + pad * 2
    strip = Image.new("RGBA", (strip_w, strip_h), (238, 238, 238, 255))
    x = pad
    for size in ICO_SIZES:
        im = images[size]
        strip.alpha_composite(im, (x, pad + (256 - size) // 2))
        x += size + pad

    # 16px 放大对照
    zoom = images[16].resize((16 * 8, 16 * 8), Image.NEAREST)
    strip.alpha_composite(zoom, (x, pad + (256 - 16 * 8) // 2))
    strip.save(OUT_STRIP, format="PNG")

    print(f"ICO      {OUT_ICO}  sizes={ICO_SIZES}")
    print(f"PNG      {OUT_PNG}")
    print(f"PNGs     {OUT_DIR}  ({len(ICO_SIZES)} files)")
    print(f"preview  {OUT_STRIP}")


if __name__ == "__main__":
    main()
