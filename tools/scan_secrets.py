"""U18 - Soát secret trong TOÀN BỘ lịch sử Git (mọi nhánh, mọi commit).

Cách chạy (ở thư mục gốc repo):
    python -I tools/scan_secrets.py .

Script làm 2 việc:
  1. Lấy giá trị THẬT trong file .env của máy bạn (DB_PASSWORD, DB_USER, LLM_API_KEY, JWT_SECRET_KEY,
     DB_CONNECTION_STRING) rồi tìm trong mọi blob từng commit. Script không in các giá trị này ra.
  2. Tìm theo mẫu các loại khóa hay gặp (Google/OpenAI/GitHub/AWS key, private key, JWT, chuỗi kết nối có mật khẩu).

Exit code 1 nếu giá trị thật trong .env xuất hiện trong lịch sử. Kết quả theo mẫu cần đọc lại bằng mắt,
vì có thể khớp nhầm, ví dụ mật khẩu demo Admin@123 được công bố có chủ đích.
"""
import collections
import os
import re
import subprocess
import sys

sys.stdout.reconfigure(encoding="utf-8")  # console Windows mặc định cp1252
repo = os.path.abspath(sys.argv[1] if len(sys.argv) > 1 else ".")


def git(*args, data=None):
    return subprocess.run(["git", "-C", repo, *args], input=data, capture_output=True, check=True).stdout


SECRET_KEYS = ("DB_PASSWORD", "DB_USER", "LLM_API_KEY", "JWT_SECRET_KEY", "DB_CONNECTION_STRING")
PLACEHOLDERS = ("your_", "replace_with_", "xxxx", "mat_khau")

real = {}
env_path = os.path.join(repo, ".env")
if os.path.exists(env_path):
    for line in open(env_path, encoding="utf-8"):
        line = line.strip()
        if "=" not in line or line.startswith("#"):
            continue
        key, value = line.split("=", 1)
        value = value.strip().strip('"')
        if key.strip() in SECRET_KEYS and len(value) >= 8 and not any(p in value for p in PLACEHOLDERS):
            real[key.strip()] = value.encode()
print("Giá trị thật lấy từ .env để dò:", sorted(real) or "(không có .env)")

PATTERNS = {
    "google_api_key": rb"AIza[0-9A-Za-z_\-]{35}",
    "openai_key": rb"\bsk-(?:proj-)?[A-Za-z0-9]{20,}",
    "github_token": rb"gh[pousr]_[A-Za-z0-9]{30,}",
    "aws_access_key": rb"AKIA[0-9A-Z]{16}",
    "jwt_token": rb"eyJ[A-Za-z0-9_\-]{10,}\.eyJ[A-Za-z0-9_\-]{10,}\.[A-Za-z0-9_\-]{10,}",
    "private_key": rb"-----BEGIN [A-Z ]*PRIVATE KEY-----",
    "supabase_pooler_user": rb"postgres\.[a-z0-9]{20}",
    "pg_uri_with_password": rb"postgres(?:ql)?://[^:\s/]+:[^@\s]{6,}@",
    "supabase_key": rb"sb_(?:publishable|secret)_[A-Za-z0-9_\-]{10,}",
    "jwt_secret_assign": rb"JWT_SECRET_KEY\s*=\s*[^\s#]{8,}",
}

objects = git("rev-list", "--all", "--objects").decode(errors="replace").splitlines()
paths = {}
for line in objects:
    parts = line.split(" ", 1)
    if len(parts) == 2:
        paths.setdefault(parts[0], parts[1])
check = git("cat-file", "--batch-check", data="\n".join(paths).encode()).decode().splitlines()
blobs = [row.split()[0] for row in check if " blob " in row]

real_hits = collections.defaultdict(set)
pattern_hits = collections.defaultdict(set)
for sha in blobs:
    data = git("cat-file", "blob", sha)
    path = paths[sha]
    for key, value in real.items():
        if value in data:
            real_hits[key].add(path)
    for name, rx in PATTERNS.items():
        for m in re.finditer(rx, data):
            pattern_hits[name].add((path, m.group(0)[:48].decode(errors="replace")))

commits = git("rev-list", "--all", "--count").decode().strip()
print(f"Đã quét {len(blobs)} blob trong {commits} commit.")
print("== Giá trị thật trong .env xuất hiện trong lịch sử:")
if real_hits:
    for key, files in sorted(real_hits.items()):
        print(f"  !! {key}: {sorted(files)}")
else:
    print("  không có")
print("== Khớp theo mẫu (đọc lại bằng mắt):")
if not pattern_hits:
    print("  không có")
for name, hits in sorted(pattern_hits.items()):
    print(f"  {name}: {len(hits)}")
    for path, text in sorted(hits)[:20]:
        print(f"    {path} | {text}")

sys.exit(1 if real_hits else 0)
