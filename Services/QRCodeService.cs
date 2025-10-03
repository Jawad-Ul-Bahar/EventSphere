using System.Drawing;
using System.Drawing.Imaging;
using QRCoder;
using ZXing;
using ZXing.Common;
using ZXing.Windows.Compatibility;

namespace collage.Services
{
    public interface IQRCodeService
    {
        string GenerateQRCode(string data);
        byte[] GenerateQRCodeImage(string data, int size = 200);
        string GenerateEventQRCode(int eventId, int registrationId);
        bool ValidateQRCode(string qrData, out int eventId, out int registrationId);
        string DecodeQRCodeFromImage(Bitmap image);
        string DecodeQRCodeFromBase64(string base64Image);
    }

    public class QRCodeService : IQRCodeService
    {
        private readonly ZXing.Windows.Compatibility.BarcodeReader _barcodeReader;

        public QRCodeService()
        {
            _barcodeReader = new ZXing.Windows.Compatibility.BarcodeReader();
            _barcodeReader.Options = new DecodingOptions
            {
                PossibleFormats = new List<BarcodeFormat> { BarcodeFormat.QR_CODE },
                TryHarder = true
            };
        }

        public string GenerateQRCode(string data)
        {
            // Generate actual QR code data
            return data;
        }

        public byte[] GenerateQRCodeImage(string data, int size = 200)
        {
            // Generate actual QR code using QRCoder library
            using var qrGenerator = new QRCodeGenerator();
            using var qrCodeData = qrGenerator.CreateQrCode(data, QRCodeGenerator.ECCLevel.Q);
            using var qrCode = new PngByteQRCode(qrCodeData);
            var qrCodeBytes = qrCode.GetGraphic(20); // 20 pixels per module
            
            // Return the QR code bytes directly without resizing for now
            return qrCodeBytes;
        }

        public string GenerateEventQRCode(int eventId, int registrationId)
        {
            // Format: EVENT:eventId:registrationId:timestamp
            var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            return $"EVENT:{eventId}:{registrationId}:{timestamp}";
        }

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

            // No time validation - QR codes are always valid
            return true;
        }

        public string DecodeQRCodeFromImage(Bitmap image)
        {
            try
            {
                var result = _barcodeReader.Decode(image);
                return result?.Text ?? string.Empty;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        public string DecodeQRCodeFromBase64(string base64Image)
        {
            try
            {
                // Remove data URL prefix if present
                if (base64Image.Contains(','))
                {
                    base64Image = base64Image.Split(',')[1];
                }

                var imageBytes = Convert.FromBase64String(base64Image);
                using var ms = new MemoryStream(imageBytes);
                using var bitmap = new Bitmap(ms);
                
                return DecodeQRCodeFromImage(bitmap);
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }
    }
}
