# 🚀 SPARK Super Easy Publishing

Chỉ cần **1 lệnh** để publish package lên bất cứ đâu bạn muốn!

## 🎯 Quick Commands

### Siêu đơn giản - chỉ 1 từ:
```powershell
# Publish lên NuGet.org (mặc định)
.\publish.ps1

# Publish lên NuGet.org
.\publish.ps1 nuget

# Publish lên GitHub Packages  
.\publish.ps1 github

# Publish lên CẢ HAI nơi
.\publish.ps1 both

# Test thử (không thật sự publish)
.\publish.ps1 test

# Xem hướng dẫn
.\publish.ps1 help
```

## 🎮 Interactive Menu
Nếu không nhớ lệnh, dùng menu tương tác:
```powershell
.\publish-menu.ps1
# → Chọn từ menu 1-4
```

## ⚡ Super Quick (cho người lazy)
Load shortcuts siêu ngắn:
```powershell
# Load shortcuts
. .\quick-commands.ps1

# Sau đó chỉ cần gõ:
pub     # → Publish to NuGet
pubg    # → Publish to GitHub  
pubb    # → Publish to Both
test    # → Test run
```

## 🔧 Setup một lần duy nhất

### Cách 1: Setup tự động (Khuyến nghị)
```powershell
# Chạy script setup
.\setup-tokens.ps1
# → Nhập GitHub token và tự động save vào .env file
```

### Cách 2: Tạo file .env thủ công
```powershell
# Copy file example
Copy-Item .env.example .env

# Edit file .env với tokens thật của bạn:
# NUGET_API_KEY=oy2at2f3te3glkr3bymaw3jd52gvlu7undkd77yroxzali
# GITHUB_TOKEN=ghp_your_actual_token_here
```

### Cách 3: Set environment variables tạm thời
```powershell
# Set cho session hiện tại
$env:GITHUB_TOKEN = "ghp_your_token_here"
$env:NUGET_API_KEY = "oy2at2f3te3glkr3bymaw3jd52gvlu7undkd77yroxzali"
```

### Cách 4: Load từ file .env
```powershell
# Load tokens từ .env file
. .\load-env.ps1
```

### 🔑 Lấy GitHub Token:
1. Đi tới: https://github.com/settings/tokens
2. **Generate new token (classic)**
3. **Scopes**: Chọn `write:packages`, `read:packages`, `repo`
4. Copy token và dùng trong setup

## 📝 Ví dụ thực tế:

```powershell
# Publish lên NuGet.org cho users dễ cài
.\publish.ps1 nuget

# Publish lên GitHub để có version control  
.\publish.ps1 github

# Publish lên cả 2 nơi (khuyến nghị)
.\publish.ps1 both

# Test trước khi publish thật
.\publish.ps1 test
```

## 🎉 Kết quả:

- ✅ **NuGet.org**: Users có thể `dotnet add package Spark`
- ✅ **GitHub Packages**: Package hiển thị trên GitHub repo
- ✅ **Auto-build**: Tự động build trước khi publish
- ✅ **Error handling**: Báo lỗi rõ ràng nếu có vấn đề

## 🤖 GitHub Actions (Tự động)

Push tag để tự động publish:
```bash
git tag v1.0.1
git push origin v1.0.1
# → Tự động publish lên cả 2 nơi
```

---

**🎯 Mục tiêu**: Làm cho việc publish package đơn giản nhất có thể - chỉ cần 1 lệnh!
