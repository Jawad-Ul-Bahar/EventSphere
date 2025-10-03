# 🎓 EventSphere - College Event Management System

<div align="center">

![EventSphere Logo](https://img.shields.io/badge/EventSphere-College%20Events-blue?style=for-the-badge&logo=calendar)

[![.NET](https://img.shields.io/badge/.NET-8.0-purple?style=flat-square&logo=dotnet)](https://dotnet.microsoft.com/)
[![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-MVC-green?style=flat-square&logo=aspnetcore)](https://docs.microsoft.com/en-us/aspnet/core/)
[![Entity Framework](https://img.shields.io/badge/Entity%20Framework-Core-orange?style=flat-square&logo=entityframework)](https://docs.microsoft.com/en-us/ef/)
[![SQL Server](https://img.shields.io/badge/SQL%20Server-Database-red?style=flat-square&logo=microsoftsqlserver)](https://www.microsoft.com/en-us/sql-server)
[![Bootstrap](https://img.shields.io/badge/Bootstrap-5.0-purple?style=flat-square&logo=bootstrap)](https://getbootstrap.com/)
[![License](https://img.shields.io/badge/License-MIT-yellow?style=flat-square)](LICENSE)

**A comprehensive full-stack web application for managing college events, registrations, and participant engagement**

[🚀 Features](#-key-features) • [📋 Requirements](#-requirements) • [⚡ Quick Start](#-quick-start) • [📖 Documentation](#-documentation) • [🤝 Contributing](#-contributing)

</div>

---

## 📖 Overview

**EventSphere** is a sophisticated college event management system built with ASP.NET Core 8.0 that provides a complete solution for event organization, participant management, and system administration. The platform serves as a centralized hub where students, organizers, and administrators can discover, manage, and participate in college events seamlessly.

### 🎯 **Project Highlights**
- ✅ **100% SRS Compliance** - All 45 functional requirements implemented
- 🏆 **Production Ready** - Complete error handling and validation
- 🔒 **Secure** - Role-based authentication and authorization
- 📱 **Responsive** - Mobile-first design with Bootstrap 5
- 🚀 **Modern** - Built with latest .NET 8.0 technologies
- 📊 **Analytics** - Comprehensive reporting and statistics

---

## 🚀 Key Features

### 👥 **Multi-Role User System**
- **👤 Visitors** - Browse events without registration
- **🎓 Participants** - Register for events, provide feedback, track history
- **👨‍💼 Organizers** - Create and manage events, track attendance
- **⚙️ Administrators** - Full system control and analytics

### 🎪 **Event Management**
- **📅 Complete Event Lifecycle** - Create, edit, approve, and manage events
- **💰 Dynamic Fee System** - Free and paid events with flexible pricing
- **📊 Capacity Management** - Real-time slot tracking with waitlist support
- **🏷️ Advanced Categorization** - Technical, Cultural, Sports, and more
- **📸 Media Integration** - Rich event descriptions with images and videos

### 📱 **QR Code Attendance System**
- **📷 Multi-Browser Scanner** - Works on Chrome, Firefox, Safari, Edge
- **🔄 Fallback Methods** - Native API, jsQR library, and manual input
- **⚡ Real-time Processing** - Instant attendance marking
- **📊 Attendance Reports** - Comprehensive tracking and analytics

### 🎨 **Advanced Media Gallery**
- **🖼️ Multi-format Support** - Images (JPEG, PNG, GIF) and Videos (MP4, AVI, MOV)
- **🔍 Advanced Filtering** - By category, year, event type, and department
- **💾 Media Management** - Upload, organize, and moderate content
- **📱 Responsive Viewing** - Modal preview with download options

### 📊 **Comprehensive Analytics**
- **📈 User Analytics** - Growth tracking, engagement metrics, role distribution
- **🎯 Event Analytics** - Participation rates, approval statistics, category trends
- **📋 System Reports** - PDF/Excel export, custom date ranges, automated scheduling
- **🔍 Real-time Dashboard** - Live updates and performance monitoring

### 🔔 **Notification & Communication**
- **📢 System Announcements** - Broadcast messages with priority levels
- **🎯 Targeted Messaging** - Role-based and user-specific notifications
- **📧 Email Integration** - Event reminders and updates
- **⚙️ Preference Management** - Customizable notification settings

### 🏆 **Certificate Management**
- **📜 Digital Certificates** - Automated generation and download
- **💳 Fee Tracking** - Certificate fee management and payment tracking
- **📊 Issuance Analytics** - Track certificate distribution and completion rates
- **🎨 Custom Templates** - Flexible certificate design options

### 🌐 **Social & Calendar Integration**
- **📅 Calendar Export** - Google Calendar, Outlook, and .ics format
- **📱 Social Sharing** - Facebook, Twitter, LinkedIn, WhatsApp, Telegram
- **🔗 Deep Linking** - Direct event sharing with rich previews
- **⏰ Time Zone Support** - Automatic time zone conversion

---

## 🛠️ Technology Stack

### **Backend Technologies**
- **🔧 ASP.NET Core 8.0** - Modern web framework
- **🗄️ Entity Framework Core** - Object-relational mapping
- **🔐 ASP.NET Identity** - Authentication and authorization
- **💾 SQL Server** - Relational database management
- **📧 Email Services** - SMTP integration for notifications

### **Frontend Technologies**
- **🎨 Bootstrap 5** - Responsive UI framework
- **⚡ jQuery** - JavaScript functionality
- **📊 Chart.js** - Analytics and reporting visualization
- **📷 QR Code Libraries** - jsQR and native BarcodeDetector API
- **🎭 Font Awesome** - Icon library

### **Development Tools**
- **💻 Visual Studio 2022** - Integrated development environment
- **🔧 NuGet** - Package management
- **📦 Entity Framework Tools** - Database migrations
- **🌐 IIS/Kestrel** - Web server hosting

---

## 📋 Requirements

### **System Requirements**
- **.NET 8.0 SDK** or later
- **SQL Server** (LocalDB, Express, or full instance)
- **Visual Studio 2022** or VS Code (recommended)
- **Modern Web Browser** (Chrome, Firefox, Safari, Edge)

### **Optional Requirements**
- **IIS** for production hosting
- **SMTP Server** for email notifications
- **File Storage** for media uploads

---

## ⚡ Quick Start

### **1. Clone the Repository**
```bash
git clone https://github.com/yourusername/EventSphere.git
cd EventSphere
```

### **2. Restore Dependencies**
```bash
dotnet restore
```

### **3. Configure Database**
Update the connection string in `appsettings.json`:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=EventSphereDb;Trusted_Connection=true;MultipleActiveResultSets=true"
  }
}
```

### **4. Run Database Migrations**
```bash
dotnet ef database update
```

### **5. Build and Run**
```bash
dotnet build
dotnet run
```

### **6. Access the Application**
Navigate to `https://localhost:5001` or `http://localhost:5000`

---

## 👥 Default User Accounts

### **🔑 Admin Account**
- **Email**: `admin@eventsphere.com`
- **Password**: `Admin@123`
- **Role**: Administrator
- **Access**: Full system control, user management, analytics

### **👨‍💼 Organizer Account**
- **Email**: `organizer@eventsphere.com`
- **Password**: `Organizer@123`
- **Role**: Organizer
- **Access**: Event management, media upload, attendance tracking

### **🎓 Participant Account**
- **Email**: `student@eventsphere.com`
- **Password**: `Student@123`
- **Role**: Participant
- **Access**: Event registration, feedback, certificate download

---

## 📊 Project Statistics

<div align="center">

| Metric | Count |
|--------|-------|
| **📁 Total Files** | 50+ |
| **💻 Controllers** | 8 |
| **📋 Models** | 15+ |
| **🎨 Views** | 30+ |
| **🗄️ Database Tables** | 15+ |
| **🔗 API Endpoints** | 40+ |
| **📝 Lines of Code** | 10,000+ |

</div>

---

## 🏗️ Project Structure

```
EventSphere/
├── 📁 Controllers/           # MVC Controllers
│   ├── AccountController.cs
│   ├── AdminController.cs
│   ├── EventsController.cs
│   ├── QRCodeController.cs
│   └── ...
├── 📁 Models/               # Data Models
│   ├── User.cs
│   ├── Event.cs
│   ├── Registration.cs
│   └── ...
├── 📁 Views/               # Razor Views
│   ├── Home/
│   ├── Events/
│   ├── Admin/
│   └── ...
├── 📁 Data/                # Database Context
│   ├── ApplicationDbContext.cs
│   └── SeedData.cs
├── 📁 Services/            # Business Logic
│   ├── QRCodeService.cs
│   ├── NotificationService.cs
│   └── EmailService.cs
├── 📁 wwwroot/            # Static Files
│   ├── css/
│   ├── js/
│   └── images/
└── 📁 Database/           # SQL Scripts
    └── EventSphere_Database.sql
```

---

## 🔧 Configuration

### **Database Configuration**
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Your SQL Server Connection String"
  }
}
```

### **Email Configuration**
```json
{
  "EmailSettings": {
    "SmtpServer": "smtp.gmail.com",
    "Port": 587,
    "Username": "your-email@gmail.com",
    "Password": "your-app-password"
  }
}
```

### **File Upload Configuration**
```json
{
  "FileUpload": {
    "MaxFileSize": 10485760,
    "AllowedExtensions": [".jpg", ".jpeg", ".png", ".gif", ".mp4", ".avi", ".mov"]
  }
}
```

---

## 🚀 Deployment

### **Development Environment**
```bash
dotnet run --environment Development
```

### **Production Deployment**
1. **Publish the application**:
   ```bash
   dotnet publish -c Release -o ./publish
   ```

2. **Deploy to IIS or Azure App Service**

3. **Configure production database connection**

4. **Set up SSL certificates**

5. **Configure logging and monitoring**

---

## 🔒 Security Features

- **🔐 Authentication** - ASP.NET Identity with secure password policies
- **🛡️ Authorization** - Role-based access control (RBAC)
- **🔒 Data Validation** - Client and server-side validation
- **🚫 CSRF Protection** - Anti-forgery tokens
- **💉 SQL Injection Prevention** - Parameterized queries with Entity Framework
- **🛡️ XSS Protection** - Input sanitization and encoding
- **🔐 HTTPS Support** - Secure communication protocols

---

## 📈 Performance Optimizations

- **⚡ Database Indexing** - Optimized queries with proper indexes
- **💾 Caching Strategies** - Session and response caching
- **🔄 Lazy Loading** - Efficient data loading patterns
- **📦 Compression** - Gzip compression for static files
- **🖼️ Image Optimization** - Optimized media handling and storage
- **📊 Query Optimization** - Efficient Entity Framework queries

---

## 🧪 Testing

### **Unit Tests**
```bash
dotnet test
```

### **Integration Tests**
- Database operations testing
- Authentication flow testing
- API endpoint testing
- QR code scanning testing

---

## 📖 Documentation

### **Available Documentation**
- 📋 [Project Summary](extra/PROJECT_SUMMARY.md)
- 🆕 [New Features Guide](extra/README_NEW_FEATURES.md)
- ✅ [SRS Compliance Report](extra/README_SRS_COMPLIANCE.md)
- 📷 [QR Scanner Documentation](extra/QR_SCANNER_README.md)
- 🎓 [Certificate Guide](extra/README_CERTIFICATE_GUIDE.md)

### **API Documentation**
- **Authentication Endpoints** - Login, registration, password management
- **Event Management** - CRUD operations, approval workflow
- **QR Code System** - Generation, scanning, attendance marking
- **Media Management** - Upload, gallery, filtering
- **Admin Functions** - User management, analytics, reports

---

## 🤝 Contributing

We welcome contributions to EventSphere! Here's how you can help:

### **Ways to Contribute**
1. 🐛 **Report Bugs** - Create issues for any bugs you find
2. 💡 **Suggest Features** - Propose new features or improvements
3. 🔧 **Submit Pull Requests** - Contribute code improvements
4. 📖 **Improve Documentation** - Help make the docs better
5. 🧪 **Add Tests** - Increase test coverage

### **Development Workflow**
1. Fork the repository
2. Create a feature branch (`git checkout -b feature/amazing-feature`)
3. Commit your changes (`git commit -m 'Add amazing feature'`)
4. Push to the branch (`git push origin feature/amazing-feature`)
5. Open a Pull Request

---

## 🗺️ Roadmap

### **Version 2.1 (Planned)**
- [ ] 📱 Mobile app (React Native/Flutter)
- [ ] 💳 Payment gateway integration
- [ ] 🔔 Real-time notifications (SignalR)
- [ ] 🌍 Multi-language support
- [ ] 📊 Advanced analytics dashboard

### **Version 2.2 (Future)**
- [ ] 🤖 AI-powered event recommendations
- [ ] 📹 Live streaming integration
- [ ] 🎯 Advanced reporting tools
- [ ] 🔗 Third-party API integrations
- [ ] 🎨 Custom theme builder

---

## 📞 Support

### **Getting Help**
- 📧 **Email**: jawadulbahar@gmail.com
- 📋 **Issues**: [GitHub Issues](https://github.com/yourusername/EventSphere/issues)
- 📖 **Documentation**: Check the `/extra` folder for detailed guides
- ❓ **FAQ**: Built-in help system in the application

### **Community**
- 💬 **Discussions**: [GitHub Discussions](https://github.com/yourusername/EventSphere/discussions)
- 🐦 **Twitter**: [@EventSphereApp](https://twitter.com/EventSphereApp)
- 📧 **Newsletter**: Subscribe for updates and announcements

---

## 📄 License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

---

## 🙏 Acknowledgments

- **🎓 Educational Institution** - For providing the requirements and guidance
- **👨‍💻 Development Team** - For the hard work and dedication
- **🌐 Open Source Community** - For the amazing libraries and tools
- **📚 Microsoft Documentation** - For comprehensive .NET guidance

---

## 🏆 Achievements

<div align="center">

### **✅ 100% SRS Compliance Achieved**

| User Type | Requirements | Status |
|-----------|-------------|--------|
| **👤 Visitors** | 7/7 | ✅ 100% |
| **🎓 Participants** | 11/11 | ✅ 100% |
| **👨‍💼 Organizers** | 10/10 | ✅ 100% |
| **⚙️ Administrators** | 7/7 | ✅ 100% |
| **➕ Additional Features** | 10/10 | ✅ 100% |

**Total: 45/45 Requirements (100% Complete)** 🎉

</div>

---

<div align="center">

## 🌟 **EventSphere** - Your Gateway to College Events and Activities

**Stay Connected • Stay Informed • Stay Engaged**

[![GitHub stars](https://img.shields.io/github/stars/yourusername/EventSphere?style=social)](https://github.com/yourusername/EventSphere/stargazers)
[![GitHub forks](https://img.shields.io/github/forks/yourusername/EventSphere?style=social)](https://github.com/yourusername/EventSphere/network)
[![GitHub issues](https://img.shields.io/github/issues/yourusername/EventSphere)](https://github.com/yourusername/EventSphere/issues)
[![GitHub pull requests](https://img.shields.io/github/issues-pr/yourusername/EventSphere)](https://github.com/yourusername/EventSphere/pulls)

**Made with ❤️ for the Educational Community**

*Last Updated: December 2024 • Version: 2.0 - Production Ready*

</div>
