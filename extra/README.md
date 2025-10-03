# EventSphere - College Event Information System

## Overview
EventSphere is a comprehensive full-stack web application designed to manage college events, registrations, and participant engagement. Built with ASP.NET Core MVC, it provides a centralized platform for students, organizers, and administrators to discover, manage, and participate in college events.

## Features

### 🎯 Core Functionality
- **Event Management**: Create, edit, and manage events with approval workflow
- **User Registration**: Secure user authentication with role-based access control
- **Event Registration**: Easy event registration with capacity management
- **Feedback System**: Comprehensive feedback and rating system
- **Media Gallery**: Upload and manage event photos and videos
- **Admin Dashboard**: Complete administrative control and analytics

### 👥 User Roles
1. **Visitor**: Browse events without registration
2. **Participant**: Register for events, provide feedback, view history
3. **Organizer**: Create and manage events, view registrations
4. **Admin**: Full system control, user management, analytics

### 🚀 Advanced Features
- **QR Code Scanner**: Multi-browser QR code scanning for attendance marking
- **Calendar Integration**: Export events to Google Calendar, Outlook, and .ics format
- **Social Sharing**: Share events on Facebook, Twitter, LinkedIn, WhatsApp, and more
- **Real-time Notifications**: Event updates and registration confirmations
- **Responsive Design**: Mobile-first, Bootstrap-based UI
- **Search & Filtering**: Advanced event discovery with multiple filters
- **Waitlist Management**: Automatic waitlist handling for full events
- **Certificate Management**: Digital certificate generation and tracking
- **Attendance Tracking**: QR code-based attendance marking system

## Technology Stack

### Backend
- **ASP.NET Core 8.0**: Web framework
- **Entity Framework Core**: ORM for database operations
- **ASP.NET Identity**: Authentication and authorization
- **SQL Server**: Database (LocalDB for development)

### Frontend
- **Bootstrap 5**: Responsive UI framework
- **Font Awesome**: Icons and visual elements
- **jQuery**: JavaScript functionality
- **Chart.js**: Analytics and reporting
- **jsQR Library**: QR code detection and processing
- **Native BarcodeDetector API**: Browser-native QR scanning

### Development Tools
- **Visual Studio 2022**: IDE
- **SQL Server Management Studio**: Database management
- **Git**: Version control

## Installation & Setup

### Prerequisites
- .NET 8.0 SDK
- SQL Server (LocalDB or full instance)
- Visual Studio 2022 (recommended)

### Steps
1. **Clone the repository**
   ```bash
   git clone <repository-url>
   cd collage
   ```

2. **Restore packages**
   ```bash
   dotnet restore
   ```

3. **Update connection string**
   - Open `appsettings.json`
   - Update the `DefaultConnection` string to point to your SQL Server instance

4. **Run database migrations**
   ```bash
   dotnet ef database update
   ```

5. **Run the application**
   ```bash
   dotnet run
   ```

6. **Access the application**
   - Navigate to `https://localhost:5001` or `http://localhost:5000`

## Default User Accounts

The application comes with pre-seeded user accounts:

### Admin Account
- **Email**: admin@eventsphere.com
- **Password**: Admin@123
- **Role**: Admin

### Organizer Account
- **Email**: organizer@eventsphere.com
- **Password**: Organizer@123
- **Role**: Organizer

### Participant Account
- **Email**: student@eventsphere.com
- **Password**: Student@123
- **Role**: Participant

## Database Schema

### Core Tables
- **Users**: User accounts and profiles
- **Events**: Event information and details
- **Registrations**: Event registration records
- **Feedback**: User feedback and ratings
- **MediaGallery**: Event photos and videos
- **Certificates**: Digital certificates
- **EventSeating**: Capacity management
- **EventWaitlist**: Waitlist management

### Additional Tables
- **CalendarSync**: Calendar integration tracking
- **EventShareLog**: Social sharing analytics
- **Attendance**: Event attendance tracking with QR code support

## QR Code Scanner

### Overview
The QR Code Scanner is a powerful feature that allows event organizers to mark attendance by scanning QR codes generated for each event registration. It supports multiple browsers and uses various fallback methods to ensure maximum compatibility.

### Features
- **Multi-Browser Support**: Works on Chrome, Firefox, Safari, Edge, and mobile browsers
- **Multiple Scanning Methods**: Native BarcodeDetector API, jsQR library, and manual input fallback
- **Beautiful UI**: Modern popup modal with student details
- **Real-time Processing**: Instant QR code detection and attendance marking
- **Error Handling**: Comprehensive error handling with user-friendly messages

### How It Works
1. **QR Code Generation**: Each event registration generates a unique QR code in format `EVENT:eventId:registrationId:timestamp`
2. **Scanning Process**: Users point their camera at the QR code
3. **Detection**: The scanner uses the best available method (Native API or jsQR library)
4. **Validation**: Server validates the QR code format and registration status
5. **Attendance Marking**: If valid, attendance is marked and confirmation popup is shown

### Browser Compatibility
| Browser | Version | Method Used | Status |
|---------|---------|-------------|---------|
| Chrome | 83+ | Native BarcodeDetector | ✅ Full Support |
| Chrome | <83 | jsQR Library | ✅ Full Support |
| Firefox | All | jsQR Library | ✅ Full Support |
| Safari | All | jsQR Library | ✅ Full Support |
| Edge | 83+ | Native BarcodeDetector | ✅ Full Support |
| Edge | <83 | jsQR Library | ✅ Full Support |
| Mobile Browsers | All | jsQR Library | ✅ Full Support |

### Usage
1. Navigate to `/QRCode/Scan` or `/QRCode/SimpleScan`
2. Allow camera access when prompted
3. Point camera at QR code
4. Wait for automatic detection
5. View attendance confirmation popup

For detailed technical documentation, see [QR_SCANNER_README.md](QR_SCANNER_README.md).

## API Endpoints

### Authentication
- `GET /Account/Login` - Login page
- `POST /Account/Login` - Login submission
- `GET /Account/Register` - Registration page
- `POST /Account/Register` - Registration submission
- `POST /Account/Logout` - Logout

### Events
- `GET /Events` - List all events
- `GET /Events/Details/{id}` - Event details
- `GET /Events/Create` - Create event form
- `POST /Events/Create` - Create event
- `GET /Events/Edit/{id}` - Edit event form
- `POST /Events/Edit/{id}` - Update event
- `GET /Events/Delete/{id}` - Delete confirmation
- `POST /Events/Delete/{id}` - Delete event

### Registration
- `GET /Registration` - User registrations
- `POST /Registration/Register` - Register for event
- `POST /Registration/Cancel` - Cancel registration
- `GET /Registration/MyEvents` - User's events

### QR Code Scanner
- `GET /QRCode/Scan` - Main QR scanner page
- `GET /QRCode/SimpleScan` - Alternative scanner page
- `POST /QRCode/ProcessQRCode` - Process scanned QR code
- `POST /QRCode/ProcessImage` - Process QR code from image
- `GET /QRCode/Attendance/{eventId}` - View event attendance

### Admin
- `GET /Admin` - Admin dashboard
- `GET /Admin/Users` - User management
- `GET /Admin/Events` - Event management
- `GET /Admin/Reports` - Analytics and reports

## Configuration

### App Settings
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=EventSphereDb;Trusted_Connection=true;MultipleActiveResultSets=true"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  }
}
```

### Environment Variables
- `ASPNETCORE_ENVIRONMENT`: Set to "Development" or "Production"
- `ASPNETCORE_URLS`: Configure application URLs

## Deployment

### Development
```bash
dotnet run --environment Development
```

### Production
1. Publish the application:
   ```bash
   dotnet publish -c Release -o ./publish
   ```

2. Deploy to IIS or Azure App Service
3. Configure production database connection
4. Set up SSL certificates
5. Configure logging and monitoring

## Security Features

- **Authentication**: ASP.NET Identity with secure password policies
- **Authorization**: Role-based access control
- **Data Validation**: Client and server-side validation
- **CSRF Protection**: Anti-forgery tokens
- **SQL Injection Prevention**: Entity Framework parameterized queries
- **XSS Protection**: Input sanitization and encoding

## Performance Optimizations

- **Database Indexing**: Optimized queries with proper indexes
- **Caching**: Session and response caching
- **Lazy Loading**: Efficient data loading
- **Compression**: Gzip compression for static files
- **CDN**: Static file delivery optimization

## Testing

### Unit Tests
```bash
dotnet test
```

### Integration Tests
- Test database operations
- Test authentication flows
- Test API endpoints

## Contributing

1. Fork the repository
2. Create a feature branch
3. Make your changes
4. Add tests for new functionality
5. Submit a pull request

## License

This project is licensed under the MIT License - see the LICENSE file for details.

## Support

For support and questions:
- Create an issue in the repository
- Contact the development team
- Check the documentation

## Roadmap

### Future Features
- [ ] Mobile app (React Native/Flutter)
- [ ] Real-time notifications (SignalR)
- [ ] Payment integration
- [ ] Advanced analytics dashboard
- [ ] Multi-language support
- [ ] API for third-party integrations
- [ ] Automated email notifications
- [x] QR code generation for events
- [x] Event check-in system
- [ ] Advanced reporting tools
- [ ] Batch QR code processing
- [ ] Offline attendance tracking
- [ ] Voice feedback for accessibility

## Changelog

### Version 1.1.0
- Added QR code scanner for attendance marking
- Multi-browser compatibility with fallback methods
- Beautiful popup modal for scan results
- Real-time attendance tracking
- Enhanced user experience

### Version 1.0.0
- Initial release
- Core event management functionality
- User authentication and authorization
- Basic admin dashboard
- Event registration system
- Feedback and rating system
- Calendar integration
- Social sharing features

---

**EventSphere** - Your gateway to college events and activities. Stay connected, stay informed.
