
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace ThirdSpace.Helpers
{
    public static class ImageUploadHelper
    {
        private const long MaxImageSize =
            5 * 1024 * 1024;

        public static async Task<string> SaveImageAsync(
            IFormFile image,
            IWebHostEnvironment environment,
            string folder)
        {
            if (image.Length == 0)
            {
                throw new InvalidDataException(
                    "The selected image is empty.");
            }

            if (image.Length > MaxImageSize)
            {
                throw new InvalidDataException(
                    "Image size cannot exceed 5 MB.");
            }

            var extension = Path
                .GetExtension(image.FileName)
                .ToLowerInvariant();

            var allowedExtensions = new[]
            {
                ".jpg",
                ".jpeg",
                ".png",
                ".webp"
            };

            if (!allowedExtensions.Contains(extension))
            {
                throw new InvalidDataException(
                    "Only JPG, JPEG, PNG and WEBP images are allowed.");
            }

            // VERIFY IMAGE FILE SIGNATURE
            using var input = image.OpenReadStream();

            var header = new byte[12];

            int bytesRead = 0;

            while (bytesRead < header.Length)
            {
                int read = await input.ReadAsync(
                    header.AsMemory(
                        bytesRead,
                        header.Length - bytesRead));

                if (read == 0)
                    break;

                bytesRead += read;
            }

            bool isJpeg =
                bytesRead >= 3 &&
                header[0] == 0xFF &&
                header[1] == 0xD8 &&
                header[2] == 0xFF;

            bool isPng =
                bytesRead >= 8 &&
                header[0] == 0x89 &&
                header[1] == 0x50 &&
                header[2] == 0x4E &&
                header[3] == 0x47 &&
                header[4] == 0x0D &&
                header[5] == 0x0A &&
                header[6] == 0x1A &&
                header[7] == 0x0A;

            bool isWebp =
                bytesRead >= 12 &&
                header[0] == 0x52 &&
                header[1] == 0x49 &&
                header[2] == 0x46 &&
                header[3] == 0x46 &&
                header[8] == 0x57 &&
                header[9] == 0x45 &&
                header[10] == 0x42 &&
                header[11] == 0x50;

            bool validImage = extension switch
            {
                ".jpg" => isJpeg,
                ".jpeg" => isJpeg,
                ".png" => isPng,
                ".webp" => isWebp,
                _ => false
            };

            if (!validImage)
            {
                throw new InvalidDataException(
                    "The selected file is not a valid supported image.");
            }

            var webRoot = environment.WebRootPath
                ?? Path.Combine(
                    environment.ContentRootPath,
                    "wwwroot");

            var uploadDirectory = Path.Combine(
                webRoot,
                "uploads",
                folder);

            Directory.CreateDirectory(uploadDirectory);

            var fileName =
                $"{Guid.NewGuid():N}{extension}";

            var filePath = Path.Combine(
                uploadDirectory,
                fileName);

            await using var stream =
                new FileStream(
                    filePath,
                    FileMode.CreateNew);

            // WRITE THE VERIFIED HEADER AND REMAINING DATA
            await stream.WriteAsync(
                header.AsMemory(0, bytesRead));

            await input.CopyToAsync(stream);

            return $"~/uploads/{folder}/{fileName}";
        }
    }
}
