// "나무 농장" 픽셀아트 로고 만들기.
// 사용법 (프로젝트 폴더에서):
//   swift Tools/make_logo.swift Docs/logo/logo.png
//   /Applications/Aseprite.app/Contents/MacOS/aseprite -b Docs/logo/logo.png --save-as Assets/Art/UI/logo.aseprite
// 글자는 쿠키런체 Regular 를 흐림 없이(안티앨리어싱 끔) 찍고 테두리·그림자를 픽셀로 그린다.
// 왼쪽 나무는 Docs/logo/tree.png 를 그대로 붙인다. 글꼴 Assets/Fonts/CookieRun-Regular.otf 가 필요하다.
import CoreGraphics
import CoreText
import Foundation
import ImageIO
import UniformTypeIdentifiers

let out = CommandLine.arguments.count > 1 ? CommandLine.arguments[1] : "logo.png"
let fontURL = URL(fileURLWithPath: "Assets/Fonts/CookieRun-Regular.otf")   // Bold 는 작게 찍으면 획이 붙어서 Regular
let fontSize: CGFloat = 42

// ---------- 색 ----------
typealias RGBA = (UInt8, UInt8, UInt8, UInt8)
func hex(_ v: UInt32) -> RGBA { (UInt8(v >> 16 & 255), UInt8(v >> 8 & 255), UInt8(v & 255), 255) }
let clear: RGBA = (0, 0, 0, 0)
let ink = hex(0x2b1a0e)          // 테두리
let shadow = hex(0x5a2f14)       // 아래 그림자
let greenTop = hex(0xc8ec78), greenMid = hex(0x7cc44c), greenBot = hex(0x4f9a3a)
let woodTop = hex(0xffe08a), woodMid = hex(0xf2a84a), woodBot = hex(0xc8702e)
let leaf = hex(0x5fae3e), leafHi = hex(0x9bd85a), leafLo = hex(0x2f6b2a)
let bark = hex(0x9a5c33), barkLo = hex(0x6b3a1a)
let grass = hex(0x7cc44c), grassLo = hex(0x4f9a3a)

// ---------- 글자 → 1비트 마스크 ----------
func textMask(_ s: String, rowsOf ref: String? = nil) -> [[Bool]] { textMaskImpl(s, rowsOf: ref) }
func textMaskImpl(_ s: String, rowsOf ref: String? = nil, rawOnly: Bool = false) -> [[Bool]] {
    let descs = CTFontManagerCreateFontDescriptorsFromURL(fontURL as CFURL) as! [CTFontDescriptor]
    let font = CTFontCreateWithFontDescriptor(descs[0], fontSize, nil)
    // 글자색을 흰색으로 (기본 검정이면 검은 바탕에 안 보임)
    let attr = NSAttributedString(string: s, attributes: [
        kCTFontAttributeName as NSAttributedString.Key: font,
        kCTForegroundColorAttributeName as NSAttributedString.Key: CGColor(gray: 1, alpha: 1),
    ])
    let line = CTLineCreateWithAttributedString(attr)
    let W = 240, H = 80
    let ctx = CGContext(data: nil, width: W, height: H, bitsPerComponent: 8, bytesPerRow: W,
                        space: CGColorSpaceCreateDeviceGray(), bitmapInfo: CGImageAlphaInfo.none.rawValue)!
    ctx.setShouldAntialias(false)
    ctx.setAllowsAntialiasing(false)
    ctx.setShouldSmoothFonts(false)
    ctx.setFillColor(gray: 0, alpha: 1); ctx.fill(CGRect(x: 0, y: 0, width: W, height: H))
    ctx.setFillColor(gray: 1, alpha: 1)
    ctx.textPosition = CGPoint(x: 8, y: 24)
    CTLineDraw(line, ctx)
    let p = ctx.data!.assumingMemoryBound(to: UInt8.self)
    var m = [[Bool]]()
    let stride = ctx.bytesPerRow
    for y in 0..<H { m.append((0..<W).map { p[y * stride + $0] > 127 }) }   // 메모리 첫 줄 = 그림 위
    if rawOnly { return m }
    // 빈 곳 잘라내기
    var rows = m.indices.filter { m[$0].contains(true) }
    if let ref = ref { rows = textRows(ref) }   // 여러 글자의 높이·기준선을 맞춤
    let cols = (0..<W).filter { x in m.contains { $0[x] } }
    if rows.isEmpty { fatalError("글자가 안 찍혔어요: \(s)") }
    return rows.map { y in cols.map { m[y][$0] } }
}

// 글자들이 차지하는 줄 범위 (한 글자씩 찍어도 세로 위치가 같게)
var rowCache = [String: [Int]]()
func textRows(_ s: String) -> [Int] {
    if let r = rowCache[s] { return r }
    let full = textMaskRaw(s)
    let r = Array((full.firstIndex { $0.contains(true) }!)...(full.lastIndex { $0.contains(true) }!))
    rowCache[s] = r
    return r
}
func textMaskRaw(_ s: String) -> [[Bool]] { textMaskImpl(s, rawOnly: true) }

// ---------- 캔버스 ----------
let CW = 200, CH = 64
var px = Array(repeating: Array(repeating: clear, count: CW), count: CH)
func put(_ x: Int, _ y: Int, _ c: RGBA) { if x >= 0, y >= 0, x < CW, y < CH { px[y][x] = c } }
func filled(_ x: Int, _ y: Int) -> Bool { x >= 0 && y >= 0 && x < CW && y < CH && px[y][x].3 > 0 }

// 글자 한 덩어리: 그림자 → 테두리 → 세로 3단 색 + 윗변 밝은 줄
func stamp(_ m: [[Bool]], at ox: Int, _ oy: Int, top: RGBA, mid: RGBA, bot: RGBA) {
    let h = m.count, w = m[0].count
    func on(_ x: Int, _ y: Int) -> Bool { y >= 0 && y < h && x >= 0 && x < w && m[y][x] }
    func near(_ x: Int, _ y: Int) -> Bool {
        for dy in -1...1 { for dx in -1...1 where on(x + dx, y + dy) { return true } }
        return false
    }
    // 글자 바깥 (테두리 밖에서 채우기). 글자 속 구멍에는 그림자를 안 넣는다
    let pw = w + 4, ph = h + 8
    var outside = Array(repeating: Array(repeating: false, count: pw), count: ph)   // (x+2, y+2)
    var stack = [(0, 0)]
    while let (x, y) = stack.popLast() {
        guard x >= 0, y >= 0, x < pw, y < ph, !outside[y][x], !near(x - 2, y - 2) else { continue }
        outside[y][x] = true
        stack += [(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)]
    }
    func isOut(_ x: Int, _ y: Int) -> Bool { x < -2 || y < -2 || x >= pw - 2 || y >= ph - 2 || outside[y + 2][x + 2] }
    for y in -1...h + 3 { for x in -1...w where isOut(x, y) && (near(x, y - 2) || near(x, y - 3)) {
        put(ox + x, oy + y, shadow)
    } }
    for y in -1...h { for x in -1...w where near(x, y) { put(ox + x, oy + y, ink) } }
    for y in 0..<h { for x in 0..<w where on(x, y) {
        let t = Double(y) / Double(h)
        var c = t < 0.38 ? top : (t < 0.72 ? mid : bot)
        if !on(x, y - 1) { c = top }   // 윗변은 밝게
        put(ox + x, oy + y, c)
    } }
}

// ---------- 나무 (왼쪽): Docs/logo/tree.png 를 그대로 1배로 붙임 ----------
let treeURL = URL(fileURLWithPath: "Docs/logo/tree.png")
func loadPixels(_ url: URL) -> [[RGBA]] {
    let src = CGImageSourceCreateWithURL(url as CFURL, nil)!
    let img = CGImageSourceCreateImageAtIndex(src, 0, nil)!
    let w = img.width, h = img.height
    var buf = [UInt8](repeating: 0, count: w * h * 4)
    let ctx = CGContext(data: &buf, width: w, height: h, bitsPerComponent: 8, bytesPerRow: w * 4,
                        space: CGColorSpaceCreateDeviceRGB(), bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
    ctx.interpolationQuality = .none
    ctx.draw(img, in: CGRect(x: 0, y: 0, width: w, height: h))
    return (0..<h).map { y in (0..<w).map { x in
        let i = (y * w + x) * 4
        let a = Int(buf[i + 3])
        if a == 0 { return clear }
        return (UInt8(min(255, Int(buf[i]) * 255 / a)), UInt8(min(255, Int(buf[i + 1]) * 255 / a)), UInt8(min(255, Int(buf[i + 2]) * 255 / a)), UInt8(a))
    } }
}
let treeImg = loadPixels(treeURL)
// 그림의 빈 테두리 빼고 실제 그려진 범위
let treeRows = treeImg.indices.filter { y in treeImg[y].contains { $0.3 > 0 } }
let treeCols = (0..<treeImg[0].count).filter { x in treeImg.contains { $0[x].3 > 0 } }
func drawTree(left: Int, bottom: Int) {
    let top = bottom - (treeRows.count - 1)
    for (dy, y) in treeRows.enumerated() { for (dx, x) in treeCols.enumerated() where treeImg[y][x].3 > 0 {
        put(left + dx, top + dy, treeImg[y][x])
    } }
}

// ---------- 글자 (한 글자씩, 사이 띄움) ----------
let title = "나무농장"
let letterGap = 3, wordGap = 9
let textY = 6
var cursor = 3 + treeCols.count + 6
var textH = 0
for (i, ch) in title.enumerated() {
    let m = textMask(String(ch), rowsOf: title)
    textH = max(textH, m.count)
    if i < 2 { stamp(m, at: cursor, textY, top: greenTop, mid: greenMid, bot: greenBot) }
    else { stamp(m, at: cursor, textY, top: woodTop, mid: woodMid, bot: woodBot) }
    cursor += m[0].count + (i == 1 ? wordGap : letterGap)
}

// ---------- 아래 풀밭 줄 ----------
let groundY = textY + textH + 7
drawTree(left: 3, bottom: groundY - 2)   // 나무 발이 풀밭 위에 닿게
let right = cursor - letterGap + 2
for x in 1...right {
    put(x, groundY - 1, ink)
    put(x, groundY, (x / 3) % 2 == 0 ? grass : hex(0x8fd05a))
    put(x, groundY + 1, grassLo)
    put(x, groundY + 2, ink)
    if x % 7 == 3 { put(x, groundY - 2, ink); put(x, groundY - 1, grass) }   // 풀잎
}
put(0, groundY, ink); put(0, groundY + 1, ink); put(right + 1, groundY, ink); put(right + 1, groundY + 1, ink)

// ---------- 잘라서 저장 ----------
var minX = CW, maxX = 0, minY = CH, maxY = 0
for y in 0..<CH { for x in 0..<CW where px[y][x].3 > 0 { minX = min(minX, x); maxX = max(maxX, x); minY = min(minY, y); maxY = max(maxY, y) } }
let pad = 2
let W = maxX - minX + 1 + pad * 2, H = maxY - minY + 1 + pad * 2
var bytes = [UInt8](repeating: 0, count: W * H * 4)
for y in 0..<H { for x in 0..<W {
    let sx = x + minX - pad, sy = y + minY - pad
    guard sx >= 0, sy >= 0, sx < CW, sy < CH else { continue }
    let c = px[sy][sx]; let i = (y * W + x) * 4
    bytes[i] = c.0; bytes[i + 1] = c.1; bytes[i + 2] = c.2; bytes[i + 3] = c.3
} }
let provider = CGDataProvider(data: Data(bytes) as CFData)!
let img = CGImage(width: W, height: H, bitsPerComponent: 8, bitsPerPixel: 32, bytesPerRow: W * 4,
                  space: CGColorSpaceCreateDeviceRGB(), bitmapInfo: CGBitmapInfo(rawValue: CGImageAlphaInfo.premultipliedLast.rawValue),
                  provider: provider, decode: nil, shouldInterpolate: false, intent: .defaultIntent)!
let dest = CGImageDestinationCreateWithURL(URL(fileURLWithPath: out) as CFURL, UTType.png.identifier as CFString, 1, nil)!
CGImageDestinationAddImage(dest, img, nil)
CGImageDestinationFinalize(dest)
print("logo \(W)x\(H) -> \(out)")
