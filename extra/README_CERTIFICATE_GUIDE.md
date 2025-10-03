# 🏆 EventSphere Certificate Guide

## How Users Earn Certificates in EventSphere

This comprehensive guide explains the complete process of earning digital certificates in the EventSphere event management system.

---

## 📋 Table of Contents

1. [Overview](#overview)
2. [Step-by-Step Process](#step-by-step-process)
3. [Certificate Types](#certificate-types)
4. [Fee Structure](#fee-structure)
5. [User Interface Guide](#user-interface-guide)
6. [Technical Requirements](#technical-requirements)
7. [Troubleshooting](#troubleshooting)
8. [FAQ](#faq)

---

## 🎯 Overview

EventSphere provides a comprehensive digital certificate system that allows users to earn verified certificates for event participation. The system ensures authenticity through QR code-based attendance verification and includes flexible fee management for both free and paid events.

### Key Features:
- ✅ **QR Code Attendance Verification**
- ✅ **Digital PDF Certificates**
- ✅ **Dynamic Fee Management**
- ✅ **Real-time Certificate Tracking**
- ✅ **Secure Download System**

---

## 📝 Step-by-Step Process

### Step 1: Register for an Event

**What to do:**
1. Navigate to the **Events** page
2. Browse available events
3. Click on an event to view details
4. Click the **"Register"** button
5. Confirm your registration

**Requirements:**
- Must be logged in to the system
- Event must be open for registration
- Must meet any eligibility criteria

**Visual Guide:**
```
Events Page → Select Event → View Details → Click Register → Confirm
```

### Step 2: Generate QR Code for Attendance

**What to do:**
1. Go to your **Dashboard**
2. Find the event in "My Upcoming Events"
3. Click **"Generate QR Code"**
4. Save or screenshot the QR code
5. Bring the QR code to the event

**Important Notes:**
- QR code is unique to your registration
- QR code contains encrypted attendance data
- Keep QR code secure until event day

**Visual Guide:**
```
Dashboard → My Upcoming Events → Generate QR Code → Save/Screenshot
```

### Step 3: Attend the Event

**What to do:**
1. Arrive at the event venue
2. Present your QR code to the event organizer
3. Organizer scans your QR code
4. Your attendance is automatically recorded
5. Participate in the event activities

**Verification Process:**
- QR code is scanned by organizer's device
- System validates your registration
- Attendance is marked in real-time
- You receive confirmation of attendance

### Step 4: Certificate Fee Payment (If Required)

**What to do:**
1. Check if the event requires certificate fees
2. Go to your **Dashboard** → **My Events**
3. Find the attended event
4. Click **"Pay Certificate Fee"** (if applicable)
5. Complete the payment process

**Fee Information:**
- Some events have separate certificate fees
- Fees are displayed during registration
- Payment is required before certificate generation
- Free events may still have certificate fees

### Step 5: Certificate Generation

**What happens:**
1. Event organizer marks the event as completed
2. System identifies all attendees
3. Certificates are automatically generated
4. Digital certificates are stored securely
5. You receive notification of certificate availability

**Timeline:**
- Certificates are typically generated within 24-48 hours
- You'll receive an email notification
- Check your dashboard for updates

### Step 6: Download Your Certificate

**What to do:**
1. Go to your **Dashboard**
2. Navigate to **"My Certificates"** section
3. Find your certificate
4. Click **"Download"** button
5. Save the PDF to your device

**Certificate Features:**
- High-quality PDF format
- Unique certificate number
- Event details and date
- Your name and participation details
- Digital signature verification

---

## 🎨 Certificate Types

### 1. Participation Certificates
- **Purpose**: Confirms event attendance
- **Requirements**: Must attend the event
- **Fee**: Usually free or minimal cost
- **Content**: Event name, date, participant name

### 2. Achievement Certificates
- **Purpose**: Recognizes specific accomplishments
- **Requirements**: Meet specific criteria during event
- **Fee**: May have higher fees
- **Content**: Achievement details, performance metrics

### 3. Completion Certificates
- **Purpose**: Confirms course/workshop completion
- **Requirements**: Complete all event sessions
- **Fee**: Varies by event type
- **Content**: Course details, completion date, grades

---

## 💰 Fee Structure

### Free Events
```
Event Registration: FREE
Certificate Fee: Variable (may be free or paid)
Total Cost: Certificate fee only
```

### Paid Events
```
Event Registration: ₹X.XX
Certificate Fee: ₹Y.YY (separate)
Total Cost: Registration + Certificate fees
```

### Fee Payment Process
1. **Registration Fee**: Paid during event registration
2. **Certificate Fee**: Paid after event attendance
3. **Payment Methods**: Online payment integration
4. **Receipts**: Digital receipts provided
5. **Refunds**: Subject to event cancellation policies

---

## 🖥️ User Interface Guide

### Dashboard - My Certificates Section

```html
<!-- Certificate Display -->
<div class="certificate-item">
    <div class="certificate-info">
        <h6>Event Title</h6>
        <small>Issued: March 15, 2024</small>
        <span class="status-badge">Available</span>
    </div>
    <div class="certificate-actions">
        <button class="btn-download">Download PDF</button>
    </div>
</div>
```

### Certificate Status Indicators

| Status | Icon | Description |
|--------|------|-------------|
| **Pending** | ⏳ | Certificate being generated |
| **Available** | ✅ | Ready for download |
| **Downloaded** | 📥 | Already downloaded |
| **Expired** | ⚠️ | Download link expired |

### Navigation Paths

```
Home → Dashboard → My Certificates
Events → Event Details → Certificate Info
Profile → Certificates → View All
```

---

## 🔧 Technical Requirements

### System Requirements
- **Browser**: Modern web browser (Chrome, Firefox, Safari, Edge)
- **Internet**: Stable internet connection
- **Device**: Desktop, tablet, or mobile device
- **JavaScript**: Must be enabled

### Certificate Generation Process

```csharp
// Certificate Model
public class Certificate
{
    public int CertificateId { get; set; }
    public int EventId { get; set; }
    public string StudentId { get; set; }
    public string CertificateUrl { get; set; }
    public DateTime IssuedOn { get; set; }
    public bool IsDownloaded { get; set; }
    public decimal? CertificateFee { get; set; }
    public bool FeePaid { get; set; }
}
```

### Database Schema

```sql
CREATE TABLE [dbo].[Certificates] (
    [CertificateId] int IDENTITY(1,1) NOT NULL,
    [EventId] int NOT NULL,
    [StudentId] nvarchar(450) NOT NULL,
    [CertificateUrl] nvarchar(255) NOT NULL,
    [IssuedOn] datetime2 NOT NULL,
    [IsDownloaded] bit NOT NULL,
    [DownloadedOn] datetime2 NULL,
    [CertificateFee] decimal(18,2) NULL,
    [FeePaid] bit NOT NULL,
    [FeePaidOn] datetime2 NULL
);
```

---

## 🔍 Troubleshooting

### Common Issues and Solutions

#### Issue: "Certificate not available"
**Possible Causes:**
- Event not yet completed
- Attendance not verified
- Certificate fee not paid

**Solutions:**
1. Check event completion status
2. Verify attendance was marked
3. Complete certificate fee payment
4. Contact event organizer

#### Issue: "Download link not working"
**Possible Causes:**
- Link expired
- Network connectivity issues
- Browser compatibility

**Solutions:**
1. Try different browser
2. Check internet connection
3. Contact support for new link
4. Clear browser cache

#### Issue: "QR code not scanning"
**Possible Causes:**
- Poor image quality
- Screen brightness issues
- QR code expired

**Solutions:**
1. Increase screen brightness
2. Ensure clear image
3. Generate new QR code
4. Contact organizer for manual check-in

### Error Messages

| Error Message | Solution |
|---------------|----------|
| "Registration not found" | Verify event registration |
| "Attendance not verified" | Contact event organizer |
| "Certificate fee required" | Complete payment process |
| "Download limit exceeded" | Contact support |

---

## ❓ FAQ

### Q: How long does it take to receive a certificate?
**A:** Certificates are typically generated within 24-48 hours after event completion. You'll receive an email notification when ready.

### Q: Can I get a certificate if I didn't attend the event?
**A:** No. Certificates are only issued to verified attendees. The system requires QR code scanning for attendance verification.

### Q: Are certificates free?
**A:** It depends on the event. Some events offer free certificates, while others may charge a separate certificate fee. Check event details during registration.

### Q: Can I download my certificate multiple times?
**A:** Yes, you can download your certificate multiple times. The system tracks downloads but doesn't limit the number of downloads.

### Q: What format are the certificates?
**A:** All certificates are provided as high-quality PDF files that can be printed or shared digitally.

### Q: How do I verify a certificate's authenticity?
**A:** Each certificate has a unique URL and verification code. Contact the event organizer or system administrator for verification.

### Q: What if I lose my certificate?
**A:** You can always re-download your certificate from your dashboard. The certificate remains available in your account.

### Q: Can I get a physical certificate?
**A:** EventSphere provides digital certificates. You can print the PDF if you need a physical copy.

---

## 📞 Support

### Getting Help

**For Technical Issues:**
- Email: support@eventsphere.com
- Phone: +1-800-EVENT-SP
- Live Chat: Available on website

**For Event-Specific Questions:**
- Contact the event organizer directly
- Check event details page
- Visit event FAQ section

**For Certificate Issues:**
- Check this guide first
- Contact system administrator
- Submit support ticket

---

## 🔄 Updates and Changes

### Version History
- **v1.0**: Initial certificate system
- **v1.1**: Added fee management
- **v1.2**: Enhanced QR code verification
- **v1.3**: Improved download system

### Recent Updates
- Enhanced certificate security
- Improved download performance
- Added certificate verification
- Updated fee management system

---

## 📄 Legal Information

### Terms of Use
- Certificates are issued at the discretion of event organizers
- Certificate fees are non-refundable unless event is cancelled
- Users must comply with event terms and conditions
- Misuse of certificates may result in account suspension

### Privacy Policy
- Personal information is protected and secure
- Certificate data is encrypted
- Download activity is logged for security
- Data is not shared with third parties

---

**Last Updated:** December 2024  
**Version:** 1.3  
**Document Type:** User Guide

---

*This guide is part of the EventSphere documentation. For technical documentation, please refer to the developer documentation.*
