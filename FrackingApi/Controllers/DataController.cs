using FrackingApi.DTOs;
using FrackingApi.Models;
using FrackingApi.Session;
using Microsoft.AspNetCore.Mvc;

namespace FrackingApi.Controllers
{
    [ApiController]
    [Route("api/data")]
    public class DataController : ControllerBase
    {
        private readonly WellDataSession _session;

        public DataController(WellDataSession session)
        {
            _session = session;
        }

        private string GetSessionId() =>
            Request.Headers.TryGetValue("X-Session-Id", out var v) ? v.ToString() : string.Empty;

        [HttpGet("{fileName}")]
        public ActionResult<DataResponse> GetData(string fileName, [FromQuery] int page = 1, [FromQuery] int pageSize = 100)
        {
            var sessionId = GetSessionId();
            if (string.IsNullOrEmpty(sessionId))
                return BadRequest("X-Session-Id header is required.");

            var files = _session.GetFiles(sessionId);
            if (!files.TryGetValue(fileName, out var records))
                return NotFound($"File '{fileName}' not found in session.");

            var total = records.Count;
            var paged = records
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(MapToDto)
                .ToList();

            return Ok(new DataResponse(fileName, total, page, pageSize, paged));
        }

        [HttpGet("gamma/{fileName}")]
        public ActionResult GetGammaData(string fileName, [FromQuery] int page = 1, [FromQuery] int pageSize = 100)
        {
            var sessionId = GetSessionId();
            if (string.IsNullOrEmpty(sessionId))
                return BadRequest("X-Session-Id header is required.");

            var files = _session.GetGammaFiles(sessionId);
            if (!files.TryGetValue(fileName, out var records))
                return NotFound($"Gamma file '{fileName}' not found in session.");

            var total = records.Count;
            var paged = records
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(r => new { r.DepthM, r.GammaRayApi })
                .ToList();

            return Ok(new { fileName, totalRecords = total, page, pageSize, records = paged });
        }

        private static WellDataRecordDto MapToDto(WellDataRecord r) => new(
            r.Time.ToString("HH:mm:ss"),
            r.TrPress, r.AnPress, r.BhPress,
            r.SlurRate, r.CfldRate,
            r.PropCon, r.BhPropCon, r.NetPress,
            r.TmtB600_3050,
            r.TmtProp, r.TmtCfld, r.TmtSlur,
            r.B525Conc, r.B534Conc, r.J604Conc, r.U028Conc,
            r.J627Conc, r.PcmGuarConc, r.J475Conc, r.J218Conc
        );
    }
}
