# 🔧 SPARK Repository & Package Setup Guide

Hướng dẫn chi tiết về việc setup source code repository và package ownership cho SPARK.

## 📂 Source Code Repository

### 0. **Setup GitHub Organization (Nếu chưa có)**

1. Đi tới [github.com](https://github.com) và đăng nhập
2. Click vào avatar → **Your organizations** → **New organization**
3. Chọn plan (Free hoặc Team)
4. Điền thông tin organization:
   - **Organization account name**: `your-company` (unique)
   - **Contact email**: Email chính thức
   - **This organization belongs to**: Chọn phù hợp
5. Invite members (optional)
6. Complete setup

### 1. **Tạo GitHub Repository**

1. Đi tới [github.com](https://github.com) và đăng nhập
2. Tạo repository mới:
   - **Owner**: Chọn **Organization** thay vì personal account
   - **Repository name**: `spark` (hoặc `SPARK`)
   - **Description**: `SPARK - Service Pack and Rapid Kit for .NET 8 Microservices`
   - **Visibility**: Public (recommended cho open source)
   - **Initialize với**: README, .gitignore (chọn VisualStudio template)

### 2. **Cập nhật Project Configuration**

Sau khi tạo repository dưới organization, cập nhật file `Spark.Libraries.csproj`:

```xml
<!-- Thay đổi các URL này với organization name -->
<PackageProjectUrl>https://github.com/YOUR_ORGANIZATION/spark</PackageProjectUrl>
<RepositoryUrl>https://github.com/YOUR_ORGANIZATION/spark</RepositoryUrl>

<!-- Thay đổi thông tin tác giả -->
<Authors>Your Real Name</Authors>
<Company>Your Organization Name</Company>
<Copyright>Copyright © 2024 Your Organization Name</Copyright>
```

### 3. **Push Code lên GitHub Organization**

```bash
# Initialize git (nếu chưa có)
git init

# Add remote repository với organization URL
git remote add origin https://github.com/YOUR_ORGANIZATION/spark.git

# Add và commit tất cả files
git add .
git commit -m "Initial commit: SPARK microservices toolkit"

# Push lên GitHub organization
git push -u origin main
```

## 📦 NuGet Package Ownership

### 1. **Package sẽ hiển thị thông tin gì?**

Khi publish package "Spark" lên NuGet.org:

#### **Trên NuGet.org Package Page:**
- **Package Name**: Spark
- **Authors**: Tên bạn đã cấu hình
- **Owners**: Tài khoản NuGet.org của bạn
- **Project URL**: Link đến GitHub repository
- **Repository**: Link đến source code
- **License**: MIT

#### **Trong Visual Studio/Package Manager:**
- **Package ID**: Spark
- **Authors**: Your Name
- **Description**: Mô tả đầy đủ của toolkit
- **Tags**: microservices, dotnet, csharp, rabbitmq, redis, etc.

### 2. **Package Ownership trên NuGet.org**

- **Owner**: Tài khoản NuGet.org mà bạn dùng để push package
- **Co-owners**: Có thể thêm sau khi publish
- **Management**: Chỉ owners mới có thể update package

### **Package Display trên NuGet.org:**

Khi publish package với organization setup:

```
Package: Spark
Authors: Your Name (actual developer)
Company: Your Organization Name
Description: Enterprise microservices toolkit for .NET 8
Repository: https://github.com/your-org/spark
License: MIT
```

**Cách hiển thị cho users:**
- Trong NuGet Package Manager: Hiển thị organization name
- Trên NuGet.org: Company field hiển thị organization
- License và repository link đều point về organization
- Professional và trustworthy appearance

### **Organization vs Personal Account:**

| Aspect | Personal Account | Organization |
|--------|------------------|--------------|
| **Trust Level** | Cá nhân developer | Công ty/Team |
| **Branding** | Tên cá nhân | Tên organization |
| **Collaboration** | Limited | Full team support |
| **Professional** | Basic | Enterprise-grade |
| **Repository URL** | github.com/user/repo | github.com/org/repo |
| **Package Company** | Optional | Organization name |

**Recommendation:** Sử dụng organization để tạo professional brand cho Spark library.

## 🔄 Workflow Hoàn Chỉnh

### **Step 1: Setup Repository**
```bash
# 1. Tạo GitHub repo dưới organization và clone về
git clone https://github.com/YOUR_ORGANIZATION/spark.git
cd spark

# 2. Copy SPARK code vào thư mục này
# 3. Cập nhật .csproj với organization URLs
```

### **Step 2: Update Project Info**
```xml
<!-- Trong Spark.Libraries.csproj -->
<Authors>Your Real Name</Authors>
<Company>Your Organization Name</Company>
<PackageProjectUrl>https://github.com/your-organization/spark</PackageProjectUrl>
<RepositoryUrl>https://github.com/your-organization/spark</RepositoryUrl>
```

### **Step 3: Build & Test**
```bash
# Build package
.\build-packages.ps1

# Test package locally
dotnet add package Spark --source ./nupkg
```

### **Step 4: Publish**
```bash
# Push code to GitHub
git add .
git commit -m "Ready for NuGet publication"
git push origin main

# Publish to NuGet
.\publish-packages.ps1 -ApiKey "your-nuget-api-key"
```

## 📋 Checklist Trước Khi Publish

### **Repository Setup:**
- [ ] GitHub repository đã được tạo và public
- [ ] Source code đã được push lên GitHub
- [ ] README.md và documentation đã cập nhật
- [ ] License file có mặt

### **Package Configuration:**
- [ ] Authors name đã cập nhật đúng
- [ ] Company name đã cập nhật (nếu có)
- [ ] Repository URLs đã cập nhật đúng
- [ ] Package description đã review
- [ ] Version number đã set đúng

### **NuGet Account:**
- [ ] Có tài khoản NuGet.org
- [ ] API key đã được tạo với scope phù hợp
- [ ] Đã test build package thành công

## 🌐 URLs Sau Khi Publish

### **Source Code:**
- **GitHub**: `https://github.com/YOUR_ORGANIZATION/spark`
- **Clone**: `git clone https://github.com/YOUR_ORGANIZATION/spark.git`

### **Package:**
- **NuGet Page**: `https://www.nuget.org/packages/Spark`
- **Install**: `dotnet add package Spark`
- **Package Manager**: Search "Spark" trong Visual Studio

## 🔒 Security & Ownership

### **Repository:**
- **Owner**: Organization account trên GitHub
- **Members**: Organization members có thể access
- **Visibility**: Recommend Public cho open source
- **Management**: Organization owners và admins quản lý

### **Package:**
- **Owner**: NuGet.org account của bạn
- **API Key**: Chỉ bạn có access
- **Co-owners**: Có thể thêm từ NuGet.org dashboard

## 💡 Best Practices

1. **Consistent Naming**: Giữ tên repository và package ID nhất quán
2. **Professional Info**: Dùng tên thật và email chính thức
3. **Documentation**: Maintain good README và changelog
4. **Versioning**: Follow semantic versioning strictly
5. **Security**: Never commit API keys hoặc credentials

## 🆘 Troubleshooting

### **Repository Issues:**
- **404 Not Found**: Check repository visibility và URL
- **Permission Denied**: Check access rights

### **Package Issues:**
- **Package Already Exists**: Someone đã dùng tên "Spark"
- **Ownership Conflicts**: Contact NuGet support nếu cần

### **Alternative Package Names:**
Nếu "Spark" đã tồn tại, có thể dùng:
- `Spark.Toolkit`
- `Spark.Microservices`
- `YourCompany.Spark`
- `Spark.Framework`

## 🏢 Lợi Ích của GitHub Organization

### **Tại sao nên dùng Organization thay vì Personal Account?**

1. **Professional Branding**:
   - Package hiển thị tên organization thay vì cá nhân
   - Tạo ấn tượng chuyên nghiệp hơn
   - Dễ nhớ và tin cậy hơn

2. **Team Collaboration**:
   - Nhiều members có thể contribute
   - Phân quyền chi tiết (read, write, admin)
   - Team discussions và project management

3. **Long-term Maintenance**:
   - Package không phụ thuộc vào một cá nhân
   - Dễ transfer ownership khi cần
   - Continuity khi team members thay đổi

4. **Repository Management**:
   - Tổ chức nhiều projects dưới một organization
   - Consistent branding across projects
   - Shared resources và documentation

### **Cấu hình hiển thị:**

**Với Personal Account:**
- Package Author: "Your Name"
- Repository: github.com/yourname/spark
- Hiển thị: Cá nhân

**Với Organization:**
- Package Author: "Your Name" (vẫn là tác giả thực)
- Company: "Your Organization Name"
- Repository: github.com/your-org/spark
- Hiển thị: Organization branding
