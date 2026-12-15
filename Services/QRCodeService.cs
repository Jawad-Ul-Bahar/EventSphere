using QRCoder;

namespace collage.Services
{
    public interface IQRCodeService
    {
        string GenerateQRCode(string data);
        byte[] GenerateQRCodeImage(string data, int size = 200);
        string GenerateEventQRCode(int eventId, int registrationId);
        bool ValidateQRCode(string qrData, out int eventId, out int registrationId);
        string DecodeQRCodeFromBase64(string base64Image);
    }

    /// <summary>
    /// Cross-platform QR generation (QRCoder PNG output, no Windows-only
    /// imaging libraries). Camera scanning is decoded in the browser with
    /// jsQR and the decoded text is posted to QRCode/ProcessQRCode, so no
    /// server-side image decoding is required.
    /// </summary>
    public class QRCodeService : IQRCodeService
    {
        public string GenerateQRCode(string data) => data;

        public byte[] GenerateQRCodeImage(string data, int size = 200)
        {
            using var qrGenerator = new QRCodeGenerator();
            using var qrCodeData = qrGenerator.CreateQrCode(data, QRCodeGenerator.ECCLevel.Q);
            using var qrCode = new PngByteQRCode(qrCodeData);
            // Pixels per module, scaled from the requested display size.
            var pixelsPerModule = Math.Clamp(size / 15, 8, 24);
            return qrCode.GetGraphic(pixelsPerModule);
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

            if (string.IsNullOrWhiteSpace(qrData))
                return false;

            var parts = qrData.Trim().Split(':');
            if (parts.Length != 4 || parts[0] != "EVENT")
                return false;

            return int.TryParse(parts[1], out eventId)
                && int.TryParse(parts[2], out registrationId);
        }

        public string DecodeQRCodeFromBase64(string base64Image)
        {
            // Intentionally not decoded on the server: the browser scanner
            // (jsQR) decodes camera frames locally and submits the text.
            // Returning empty makes the caller ask for a rescan/manual code.
            return string.Empty;
        }
    }
}
