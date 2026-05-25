using FrackingApi.DTOs;
using FrackingApi.Models;
using FrackingApi.Services;
using FrackingApi.Session;
using Microsoft.AspNetCore.Mvc;

namespace FrackingApi.Controllers
{
    [ApiController]
    [Route("api/files")]
    public class FilesController : ControllerBase
    {
        private readonly WellDataSession _session;
        private readonly WellDataExtractService _extractor;

        public FilesController(WellDataSession session, WellDataExtractService extractor)
        {
            _session = session;
            _extractor = extractor;
        }

        private string GetSessionId() =>
            Request.Headers.TryGetValue("X-Session-Id", out var v) ? v.ToString() : string.Empty;

        [HttpPost("upload")]
        public async Task<ActionResult<UploadResponse>> Upload(IList<IFormFile> files)
        {
            var sessionId = GetSessionId();
            if (string.IsNullOrEmpty(sessionId))
                return BadRequest("X-Session-Id header is required.");

            var uploaded = new List<UploadedFileInfo>();

            // Сортуємо файли за номером стадії перед збереженням
            var sortedFiles = files
                .OrderBy(f => WellDataExtractService.SortByStageNumber(
                    new[] { System.IO.Path.GetFileNameWithoutExtension(f.FileName) }).First())
                .ToList();

            foreach (var formFile in sortedFiles)
            {
                if (formFile.Length == 0) continue;

                try
                {
                    using var stream = formFile.OpenReadStream();
                    var records = await _extractor.ReadWellDataFileAsync(stream);
                    var name = System.IO.Path.GetFileNameWithoutExtension(formFile.FileName);
                    _session.AddFile(sessionId, name, records);
                    uploaded.Add(new UploadedFileInfo(name, records.Count));
                }
                catch (Exception ex)
                {
                    return BadRequest($"Error processing {formFile.FileName}: {ex.Message}");
                }
            }

            var allFiles = _session.GetFiles(sessionId);
            return Ok(new UploadResponse(sessionId, uploaded, allFiles.Count));
        }

        [HttpGet]
        public ActionResult<FileListResponse> GetFiles()
        {
            var sessionId = GetSessionId();
            if (string.IsNullOrEmpty(sessionId))
                return BadRequest("X-Session-Id header is required.");

            var files = _session.GetFiles(sessionId);

            var fileInfos = files.Select(kvp =>
            {
                var records = kvp.Value;
                return new FileInfoDto(
                    kvp.Key,
                    records.Count,
                    records.Count > 0 ? records.First().Time.ToString("HH:mm:ss") : null,
                    records.Count > 0 ? records.Last().Time.ToString("HH:mm:ss") : null
                );
            }).ToList();

            return Ok(new FileListResponse(fileInfos));
        }

        [HttpDelete("{fileName}")]
        public IActionResult DeleteFile(string fileName)
        {
            var sessionId = GetSessionId();
            if (string.IsNullOrEmpty(sessionId))
                return BadRequest("X-Session-Id header is required.");

            _session.RemoveFile(sessionId, fileName);
            return NoContent();
        }

        [HttpDelete]
        public IActionResult ClearSession()
        {
            var sessionId = GetSessionId();
            if (string.IsNullOrEmpty(sessionId))
                return BadRequest("X-Session-Id header is required.");

            _session.ClearSession(sessionId);
            return NoContent();
        }

        [HttpGet("parameters")]
        public ActionResult<object> GetParameters()
        {
            return Ok(new { parameters = AllParameters.All });
        }

        [HttpPost("upload-gamma")]
        public async Task<ActionResult<UploadResponse>> UploadGamma(IList<IFormFile> files)
        {
            var sessionId = GetSessionId();
            if (string.IsNullOrEmpty(sessionId))
                return BadRequest("X-Session-Id header is required.");

            var uploaded = new List<UploadedFileInfo>();
            foreach (var formFile in files)
            {
                if (formFile.Length == 0) continue;
                using var stream = formFile.OpenReadStream();
                var records = await _extractor.ReadGammaRayFileAsync(stream);
                var name = Path.GetFileNameWithoutExtension(formFile.FileName);
                _session.AddGammaFile(sessionId, name, records);
                uploaded.Add(new UploadedFileInfo(name, records.Count));
            }
            return Ok(new UploadResponse(sessionId, uploaded, _session.GetGammaFiles(sessionId).Count));
        }

        [HttpGet("gamma")]
        public ActionResult GetGammaFiles()
        {
            var sessionId = GetSessionId();
            if (string.IsNullOrEmpty(sessionId))
                return BadRequest("X-Session-Id header is required.");

            var files = _session.GetGammaFiles(sessionId);
            var infos = files.Select(kvp => new { name = kvp.Key, recordCount = kvp.Value.Count }).ToList();
            return Ok(new { files = infos });
        }

        [HttpDelete("gamma/{fileName}")]
        public IActionResult DeleteGammaFile(string fileName)
        {
            var sessionId = GetSessionId();
            if (string.IsNullOrEmpty(sessionId))
                return BadRequest("X-Session-Id header is required.");
            _session.RemoveGammaFile(sessionId, fileName);
            return NoContent();
        }

        [HttpPost("upload-raw")]
        public async Task<IActionResult> UploadRaw(IList<IFormFile> files)
        {
            var sessionId = GetSessionId();
            foreach (var f in files)
            {
                using var ms = new MemoryStream();
                await f.CopyToAsync(ms);
                _session.AddRawFile(sessionId, Path.GetFileNameWithoutExtension(f.FileName), ms.ToArray());
            }
            return Ok();
        }
    }
}
