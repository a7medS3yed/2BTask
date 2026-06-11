using _2BTask.Shared;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using QRCoder;
using System.Text;
using System.Text.RegularExpressions;

namespace _2BTask.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class FileImageController : ControllerBase
    {
        [HttpPost("replace-images")]
        public async Task<IActionResult> ReplaceImages(IFormFile file)
        {
            var streamId = Guid.NewGuid().ToString();
            var imageUrl = "https://play-lh.googleusercontent.com/6dN3RXGBOzUnG1zLa2pIlgCMA3Hb0FFwnLc0An-DuL3QuSXjj1qeD3KMFR9jpXZtJDnrRiqVeE3oOIrhNdjvNw";
            var QRCodeUrl = "https://invoicing.eta.gov.eg/receipts/search/412e5e023b632b2e32c0fc67df9671ee91450ecc236b2a532543ba47213f25a6/share/2024-11-12T00:00:00Z#Total:16384.1000,IssuerRIN:220631298";


            if (file is null || file.Length == 0)
                return BadRequest(new { error = "No file uploaded." });

            // --- Read file ---
            string htmlContent;
            using (var reader = new StreamReader(file.OpenReadStream(), Encoding.UTF8))
            {
                htmlContent = await reader.ReadToEndAsync();
            }

            var param = new ReplaceImagesParam
            {
                Html = htmlContent,
                Image2BUrl = imageUrl,
                StreamId = streamId,
                QrCodeUrl = QRCodeUrl
            };

            var processedHtml = ReplaceStreamImage(param);

            var outputFileName = $"2B_{Path.GetFileName(file.FileName)}";
            var bytes = Encoding.UTF8.GetBytes(processedHtml);

            return File(bytes, "text/html", outputFileName);
        }

        [ApiExplorerSettings(IgnoreApi = true)]
        private string ReplaceStreamImage(ReplaceImagesParam param)
        {
            if (string.IsNullOrWhiteSpace(param.Html))
                throw new ArgumentException("HTML content cannot be empty.");

            if (string.IsNullOrWhiteSpace(param.Image2BUrl))
                throw new ArgumentException("Image URL cannot be empty.");

            if (string.IsNullOrWhiteSpace(param.QrCodeUrl))
                throw new ArgumentException("QrCode URL cannot by empty.");

            var imgPattern = new Regex(
                @"<img\s[^>]*src=""&amp;StreamID=[^""]*""[^>]*/?>",
                RegexOptions.IgnoreCase | RegexOptions.Compiled
            );

            bool flag = false;

            var newImg = "";

            if (!string.IsNullOrWhiteSpace(param.StreamId))
                newImg = $@"<img alt=""Image"" src=""{param.Image2BUrl}"" data-stream-id=""{param.StreamId}"" style=""position:relative;height:100%; left:40px"" />";

            var imageQrCode = GenerateQrCodeBase64(param.QrCodeUrl);

            var qrCodeImage = $@"<img alt=""Qr code image"" src=""{imageQrCode}"" style=""position:relative; height:100%;"" />";

            return imgPattern.Replace(param.Html, match =>
            {
                if (flag)
                    return qrCodeImage;

                flag = true;
                return newImg;
            });
        }

        [ApiExplorerSettings(IgnoreApi = true)]
        private string GenerateQrCodeBase64(string url)
        {
            using var qrGenerator = new QRCodeGenerator();
            using var qrCodeData = qrGenerator.CreateQrCode(url, QRCodeGenerator.ECCLevel.Q);

            using var qrCode = new PngByteQRCode(qrCodeData);
            byte[] qrBytes = qrCode.GetGraphic(20);

            return "data:image/png;base64," + Convert.ToBase64String(qrBytes);
        }
    }
}
