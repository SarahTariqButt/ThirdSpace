
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace ThirdSpace.Helpers
{
    public static class MediaUploadHelper
    {
        private const long MaxVideoSize =
            20 * 1024 * 1024;

        public static async Task<string> SaveStoryAsync(
            IFormFile media,
            IWebHostEnvironment environment)
        {
            if (media.Length == 0)
            {
                throw new InvalidDataException(
                    "Please select a photo or video.");
            }

            var extension = Path
                .GetExtension(media.FileName)
                .ToLowerInvariant();

            // IMAGE STORY
            if (extension == ".jpg" ||
                extension == ".jpeg" ||
                extension == ".png" ||
                extension == ".webp")
            {
                return await ImageUploadHelper
                    .SaveImageAsync(
                        media,
                        environment,
                        "stories");
            }

            // VIDEO STORY
            if (extension != ".mp4")
            {
                throw new InvalidDataException(
                    "Only JPG, PNG, WEBP and MP4 files are allowed.");
            }

            if (media.Length > MaxVideoSize)
            {
                throw new InvalidDataException(
                    "Video size cannot exceed 20 MB.");
            }

            using var input = media.OpenReadStream();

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

            // BASIC MP4 FILE SIGNATURE CHECK
            bool isMp4 =
                bytesRead >= 12 &&
                header[4] == 0x66 &&
                header[5] == 0x74 &&
                header[6] == 0x79 &&
                header[7] == 0x70;

            if (!isMp4)
            {
                throw new InvalidDataException(
                    "The selected file is not a supported MP4 video.");
            }

            var webRoot = environment.WebRootPath
                ?? Path.Combine(
                    environment.ContentRootPath,
                    "wwwroot");

            var directory = Path.Combine(
                webRoot,
                "uploads",
                "stories");

            Directory.CreateDirectory(directory);

            var fileName =
                $"{Guid.NewGuid():N}.mp4";

            var filePath = Path.Combine(
                directory,
                fileName);

            await using var output =
                new FileStream(
                    filePath,
                    FileMode.CreateNew);

            await output.WriteAsync(
                header.AsMemory(0, bytesRead));

            await input.CopyToAsync(output);

            return $"~/uploads/stories/{fileName}";
        }
    }
}
