import re
import urllib.request
from pathlib import Path

ua = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/122.0.0.0 Safari/537.36"
req = urllib.request.Request(
    "https://fonts.googleapis.com/css2?family=Changa:wght@500;600;700;800&family=Rubik:wght@400;500;600;700&display=swap",
    headers={"User-Agent": ua},
)
css = urllib.request.urlopen(req, timeout=30).read().decode("utf-8")
font_dir = Path(r"C:\Dev\Personal\qubell\web\public\fonts")
known = {
    "2-cm9JNi2YuVOUckY5y-au8.woff2": "lb-1.woff2",
    "2-cm9JNi2YuVOUckaJy-au8.woff2": "lb-2.woff2",
    "2-cm9JNi2YuVOUckZpy-.woff2": "lb-3.woff2",
    "iJWKBXyIfDnIV7nErXyi0A.woff2": "lb-4.woff2",
    "iJWKBXyIfDnIV7nMrXyi0A.woff2": "lb-5.woff2",
    "iJWKBXyIfDnIV7nFrXyi0A.woff2": "lb-6.woff2",
    "iJWKBXyIfDnIV7nDrXyi0A.woff2": "lb-7.woff2",
    "iJWKBXyIfDnIV7nPrXyi0A.woff2": "lb-8.woff2",
    "iJWKBXyIfDnIV7nBrXw.woff2": "lb-9.woff2",
}
urls = set(re.findall(r"https://fonts\.gstatic\.com/s/[^)]+\.woff2", css))
missing = []
for url in urls:
    name = url.rsplit("/", 1)[-1]
    local = known.get(name)
    if not local or not (font_dir / local).exists():
        missing.append(name)
        continue
    css = css.replace(url, f"/fonts/{local}")
out = Path(r"C:\Dev\Personal\qubell\web\src\styles\fonts.css")
out.write_text(css, encoding="utf-8")
print("urls", len(urls), "missing", missing, "bytes", out.stat().st_size)
print("gstatic left", "fonts.gstatic" in css)
