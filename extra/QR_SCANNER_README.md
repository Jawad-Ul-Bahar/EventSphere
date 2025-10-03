# QR Code Scanner - Technical Documentation

## Overview
This QR Code Scanner is a web-based application built with ASP.NET Core that allows users to scan QR codes for attendance marking. The scanner supports multiple browsers and uses various fallback methods to ensure maximum compatibility.

## Features
- ✅ **Multi-Browser Support**: Works on Chrome, Firefox, Safari, Edge, and mobile browsers
- ✅ **Multiple Scanning Methods**: Native BarcodeDetector API, jsQR library, and manual input fallback
- ✅ **Beautiful UI**: Modern popup modal with student details
- ✅ **Real-time Processing**: Instant QR code detection and attendance marking
- ✅ **Error Handling**: Comprehensive error handling with user-friendly messages
- ✅ **Responsive Design**: Works on desktop and mobile devices

## How It Works

### 1. QR Code Format
QR codes are generated in the format: `EVENT:eventId:registrationId:timestamp`
- **Example**: `EVENT:4:6:1757622453`
- **Event ID**: 4
- **Registration ID**: 6
- **Timestamp**: 1757622453 (Unix timestamp)

### 2. Scanning Process Flow

```mermaid
graph TD
    A[User Opens Scanner] --> B[Camera Access Request]
    B --> C{Camera Available?}
    C -->|Yes| D[Start Camera Stream]
    C -->|No| E[Show Manual Input]
    D --> F[Try Native BarcodeDetector]
    F --> G{Supported?}
    G -->|Yes| H[Use Native API]
    G -->|No| I[Load jsQR Library]
    I --> J{Loaded Successfully?}
    J -->|Yes| K[Use Canvas Detection]
    J -->|No| L[Show Manual Input]
    H --> M[QR Code Detected]
    K --> M
    M --> N[Send to Server]
    N --> O[Validate QR Code]
    O --> P{Valid?}
    P -->|Yes| Q[Mark Attendance]
    P -->|No| R[Show Error]
    Q --> S[Show Success Popup]
    R --> T[Show Error Popup]
```

### 3. Multi-Method Scanning Strategy

#### Method 1: Native BarcodeDetector API (Preferred)
- **Browsers**: Chrome 83+, Edge 83+
- **Performance**: Fastest and most reliable
- **Implementation**: Uses browser's built-in QR detection

```javascript
async function ensureBarcodeDetector() {
    if (!('BarcodeDetector' in window)) return null;
    try {
        const formats = await BarcodeDetector.getSupportedFormats();
        if (formats && formats.includes('qr_code')) {
            return new BarcodeDetector({ formats: ['qr_code'] });
        }
    } catch (err) {
        console.log('BarcodeDetector not available:', err);
    }
    return null;
}
```

#### Method 2: jsQR Library (Fallback)
- **Browsers**: All modern browsers
- **Performance**: Good, uses canvas-based detection
- **Implementation**: Draws video frames to canvas and processes with jsQR

```javascript
async function scanWithJsQR() {
    if (!jsQR || !scanning) return;
    
    const video = document.getElementById('videoEl');
    const canvas = document.createElement('canvas');
    const context = canvas.getContext('2d');
    
    canvas.width = video.videoWidth || video.clientWidth;
    canvas.height = video.videoHeight || video.clientHeight;
    
    context.drawImage(video, 0, 0, canvas.width, canvas.height);
    const imageData = context.getImageData(0, 0, canvas.width, canvas.height);
    const code = jsQR(imageData.data, imageData.width, imageData.height);
    
    if (code) {
        onScanSuccess(code.data);
        return;
    }
    
    requestAnimationFrame(scanWithJsQR);
}
```

#### Method 3: Manual Input (Last Resort)
- **Browsers**: All browsers
- **Performance**: N/A (user input)
- **Implementation**: Text input field for manual QR code entry

### 4. Server-Side Processing

#### QR Code Validation
```csharp
public bool ValidateQRCode(string qrData, out int eventId, out int registrationId)
{
    eventId = 0;
    registrationId = 0;

    if (string.IsNullOrEmpty(qrData))
        return false;

    var parts = qrData.Split(':');
    if (parts.Length != 4 || parts[0] != "EVENT")
        return false;

    if (!int.TryParse(parts[1], out eventId) || !int.TryParse(parts[2], out registrationId))
        return false;

    return true;
}
```

#### Attendance Marking
```csharp
[HttpPost]
public async Task<IActionResult> ProcessQRCode([FromForm] string qrData)
{
    // Validate QR code format
    if (!_qrCodeService.ValidateQRCode(qrData, out var eventId, out var registrationId))
    {
        return Json(new { success = false, message = "Invalid or expired QR code." });
    }

    // Check if registration exists and is confirmed
    var registration = await _context.Registrations
        .Include(r => r.Event)
        .Include(r => r.Student)
        .FirstOrDefaultAsync(r => r.RegistrationId == registrationId && r.EventId == eventId && r.Status == "confirmed");

    if (registration == null)
    {
        return Json(new { success = false, message = "Registration not found or not confirmed." });
    }

    // Check if already marked attendance
    var existingAttendance = await _context.Attendances
        .FirstOrDefaultAsync(a => a.EventId == eventId && a.StudentId == registration.StudentId);

    if (existingAttendance != null)
    {
        return Json(new { 
            success = false, 
            message = $"Attendance already marked for {registration.Student.FullName} at {existingAttendance.MarkedOn:MMM dd, yyyy 'at' hh:mm}.",
            alreadyMarked = true
        });
    }

    // Mark attendance
    var attendance = new Attendance
    {
        EventId = eventId,
        StudentId = registration.StudentId,
        Attended = true,
        MarkedOn = DateTime.UtcNow,
        QRCode = qrData
    };

    _context.Attendances.Add(attendance);
    await _context.SaveChangesAsync();

    return Json(new { 
        success = true, 
        message = $"Attendance marked successfully for {registration.Student.FullName}.",
        studentName = registration.Student.FullName,
        studentId = registration.Student.Id,
        studentEmail = registration.Student.Email,
        studentPhone = registration.Student.PhoneNumber,
        eventTitle = registration.Event.Title,
        eventId = eventId,
        registrationId = registrationId,
        markedAt = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss")
    });
}
```

## File Structure

```
Views/QRCode/
├── Scan.cshtml              # Main scanner page
├── SimpleScan.cshtml        # Alternative scanner page
└── Attendance.cshtml        # Attendance management

Controllers/
└── QRCodeController.cs      # API endpoints for QR processing

Services/
└── QRCodeService.cs         # QR code generation and validation

wwwroot/js/
├── qr-scan-debug.js         # Debug utilities (commented out)
└── simple-qr-scanner.js     # Alternative scanner implementation
```

## Key Components

### 1. Scanner Interface (`Scan.cshtml`)
- **Camera Stream**: Displays live camera feed
- **QR Detection**: Multiple detection methods
- **Status Display**: Shows current scanner state
- **Control Buttons**: Start/Stop scanning

### 2. Popup Modal
- **Loading State**: Shows spinner while processing
- **Success Modal**: Displays student and event details
- **Error Modal**: Shows error messages
- **Responsive Design**: Works on all screen sizes

### 3. API Endpoints
- `POST /QRCode/ProcessQRCode`: Main attendance marking endpoint
- `POST /QRCode/ProcessImage`: Image-based QR processing
- `GET /QRCode/Scan`: Scanner page
- `GET /QRCode/SimpleScan`: Alternative scanner page

## Browser Compatibility

| Browser | Version | Method Used | Status |
|---------|---------|-------------|---------|
| Chrome | 83+ | Native BarcodeDetector | ✅ Full Support |
| Chrome | <83 | jsQR Library | ✅ Full Support |
| Firefox | All | jsQR Library | ✅ Full Support |
| Safari | All | jsQR Library | ✅ Full Support |
| Edge | 83+ | Native BarcodeDetector | ✅ Full Support |
| Edge | <83 | jsQR Library | ✅ Full Support |
| Mobile Browsers | All | jsQR Library | ✅ Full Support |

## Security Features

1. **QR Code Validation**: Ensures QR codes are properly formatted
2. **Registration Verification**: Checks if registration exists and is confirmed
3. **Duplicate Prevention**: Prevents marking attendance twice
4. **HTTPS Support**: Works with secure connections
5. **Input Sanitization**: Properly escapes user input

## Error Handling

### Client-Side Errors
- Camera access denied
- QR detection failed
- Network connection issues
- Invalid QR code format

### Server-Side Errors
- Invalid QR code format
- Registration not found
- Already marked attendance
- Database connection issues

## Performance Optimizations

1. **Efficient Scanning**: Uses `requestAnimationFrame` for smooth scanning
2. **Canvas Optimization**: Only processes video frames when needed
3. **Memory Management**: Properly cleans up camera streams
4. **CDN Fallbacks**: Multiple CDN sources for library loading

## Usage Instructions

### For Users
1. Open the scanner page
2. Allow camera access when prompted
3. Point camera at QR code
4. Wait for automatic detection
5. View attendance confirmation popup

### For Developers
1. Ensure camera permissions are granted
2. Use HTTPS for production (required for camera access)
3. Test on multiple browsers
4. Monitor console for any errors

## Troubleshooting

### Common Issues
1. **Camera not working**: Check HTTPS and permissions
2. **QR not detected**: Ensure good lighting and QR code quality
3. **Network errors**: Check server connectivity
4. **Invalid QR code**: Verify QR code format

### Debug Mode
Debug mode is commented out in production but can be enabled by uncommenting the debug sections in `Scan.cshtml`.

## Future Enhancements

1. **Batch Processing**: Multiple QR codes at once
2. **Offline Support**: Cache attendance data locally
3. **Analytics**: Track scanning statistics
4. **Custom Themes**: User-configurable UI themes
5. **Voice Feedback**: Audio confirmation for accessibility

## Technical Requirements

- **ASP.NET Core 8.0+**
- **Entity Framework Core**
- **Modern Web Browser**
- **Camera Access**
- **HTTPS (for production)**

## License

This project is part of the EventSphere application and follows the same licensing terms.
