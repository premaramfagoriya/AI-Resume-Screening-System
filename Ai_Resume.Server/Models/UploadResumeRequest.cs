using Microsoft.AspNetCore.Http;

public class UploadResumeRequest
{
    public IFormFile File { get; set; }

    public string Name { get; set; }

    public string Email { get; set; }
}