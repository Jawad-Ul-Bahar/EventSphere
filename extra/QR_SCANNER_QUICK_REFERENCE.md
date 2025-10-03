# QR Scanner - Quick Reference Guide

## Quick Start

### For Users
1. **Open Scanner**: Go to `/QRCode/Scan`
2. **Allow Camera**: Click "Allow" when prompted
3. **Scan QR Code**: Point camera at QR code
4. **View Result**: See attendance confirmation popup

### For Developers

#### Key Files
```
Views/QRCode/Scan.cshtml          # Main scanner page
Controllers/QRCodeController.cs   # API endpoints
Services/QRCodeService.cs         # QR validation logic
wwwroot/js/qr-scan-debug.js       # Debug utilities
```

#### QR Code Format
```
EVENT:eventId:registrationId:timestamp
Example: EVENT:4:6:1757622453
```

#### API Endpoints
```
POST /QRCode/ProcessQRCode
Content-Type: application/x-www-form-urlencoded
Body: qrData=EVENT:4:6:1757622453
```

#### Response Format
```json
{
  "success": true,
  "message": "Attendance marked successfully for John Doe.",
  "studentName": "John Doe",
  "studentId": "c2b39458-95ab-4c1e-adff-135a43365d7c",
  "studentEmail": "john@example.com",
  "studentPhone": "+1234567890",
  "eventTitle": "Tech Conference 2024",
  "eventId": 4,
  "registrationId": 6,
  "markedAt": "2024-09-11 23:32:30"
}
```

## Troubleshooting

### Common Issues
| Issue | Solution |
|-------|----------|
| Camera not working | Check HTTPS, allow permissions |
| QR not detected | Ensure good lighting, clean QR code |
| "No QR code data received" | Check network, verify QR format |
| Scanner not starting | Try different browser, check console |

### Debug Mode
Uncomment debug sections in `Scan.cshtml`:
```html
<!-- Debug section commented out for production
<div class="btn-row">
    <button id="runDiagnosticsBtn">Run Diagnostics</button>
    <button id="copyDiagnosticsBtn">Copy Logs</button>
</div>
-->
```

### Browser Support
- **Chrome 83+**: Native BarcodeDetector (fastest)
- **Other browsers**: jsQR library fallback
- **No camera**: Manual input fallback

## Code Examples

### Generate QR Code
```csharp
var qrData = _qrCodeService.GenerateEventQRCode(eventId, registrationId);
// Returns: "EVENT:4:6:1757622453"
```

### Validate QR Code
```csharp
if (_qrCodeService.ValidateQRCode(qrData, out var eventId, out var registrationId))
{
    // Process valid QR code
}
```

### JavaScript Scanning
```javascript
// Start scanner
await startScanner();

// Handle scan success
function onScanSuccess(decodedText) {
    console.log('QR Code:', decodedText);
    markAttendance(decodedText);
}
```

## Configuration

### Camera Constraints
```javascript
const constraints = {
    video: { 
        facingMode: { ideal: 'environment' }, 
        width: { ideal: 1280 }, 
        height: { ideal: 720 } 
    },
    audio: false
};
```

### QR Validation Settings
```csharp
// In QRCodeService.cs
public bool ValidateQRCode(string qrData, out int eventId, out int registrationId)
{
    // No time validation - QR codes are always valid
    // Format: EVENT:eventId:registrationId:timestamp
}
```

## Performance Tips

1. **Use HTTPS**: Required for camera access
2. **Good Lighting**: Better QR detection
3. **Stable Camera**: Hold device steady
4. **Clean QR Code**: High contrast, no damage
5. **Close Distance**: 6-12 inches from QR code

## Security Notes

- QR codes contain no sensitive data
- Validation happens server-side
- Duplicate attendance is prevented
- All inputs are sanitized
- HTTPS required for production

## Testing

### Test QR Codes
```
EVENT:1:1:1757622453  # Valid format
EVENT:999:999:1757622453  # Non-existent registration
INVALID:FORMAT  # Invalid format
```

### Manual Testing
1. Generate test QR code
2. Open scanner page
3. Scan or manually enter QR data
4. Verify attendance is marked
5. Check for duplicate prevention

---

**Need more details?** See [QR_SCANNER_README.md](QR_SCANNER_README.md) for complete documentation.
