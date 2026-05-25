using FrackingApi.Models;
using System.Text.RegularExpressions;
using System.Globalization;

namespace FrackingApi.Services
{
    public class WellDataExtractService
    {
        // Веб-версія: читає з Stream (IFormFile)
        public async Task<List<WellDataRecord>> ReadWellDataFileAsync(Stream stream)
        {
            var file = new List<WellDataRecord>();

            using var reader = new StreamReader(stream, leaveOpen: true);
            await reader.ReadLineAsync(); // Назви колонок
            await reader.ReadLineAsync(); // Одиниці вимірювання
            await reader.ReadLineAsync(); // Роздільна лінія

            string? line;
            while ((line = await reader.ReadLineAsync()) != null)
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                var record = ParseDataLine(line);
                if (record != null)
                    file.Add(record);
            }

            return file;
        }

        // Сортування файлів за номером стадії (_STG N)
        public static IEnumerable<string> SortByStageNumber(IEnumerable<string> fileNames)
        {
            var regex = new Regex(@"_STG (\d+)", RegexOptions.IgnoreCase);
            return fileNames.OrderBy(name =>
            {
                var match = regex.Match(name);
                if (match.Success && int.TryParse(match.Groups[1].Value, out int num))
                    return num;
                return int.MaxValue;
            });
        }

        private WellDataRecord? ParseDataLine(string line)
        {
            try
            {
                var parts = line.Split('\t');

                if (parts.Length < 19)
                    return null;

                var record = new WellDataRecord();

                if (!DateTime.TryParseExact(parts[0], "MM:dd:yyyy:HH:mm:ss",
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out DateTime time))
                {
                    return null;
                }

                record.Time = time;
                record.TrPress = ParseDouble(parts[1]);
                record.AnPress = ParseDouble(parts[2]);
                record.BhPress = ParseDouble(parts[3]);
                record.SlurRate = ParseDouble(parts[4]);
                record.CfldRate = ParseDouble(parts[5]);
                record.PropCon = ParseDouble(parts[6]);
                record.BhPropCon = ParseDouble(parts[7]);
                record.NetPress = ParseDouble(parts[8]);

                int offset = 0;
                if (parts.Length == 21)
                {
                    record.TmtB600_3050 = ParseDouble(parts[9]);
                    offset = 1;
                }
                else
                {
                    record.TmtB600_3050 = 0.0;
                }

                record.TmtProp = ParseDouble(parts[9 + offset]);
                record.TmtCfld = ParseDouble(parts[10 + offset]);
                record.TmtSlur = ParseDouble(parts[11 + offset]);
                record.B525Conc = ParseDouble(parts[12 + offset]);
                record.B534Conc = ParseDouble(parts[13 + offset]);
                record.J604Conc = ParseDouble(parts[14 + offset]);
                record.U028Conc = ParseDouble(parts[15 + offset]);
                record.J627Conc = ParseDouble(parts[16 + offset]);
                record.PcmGuarConc = ParseDouble(parts[17 + offset]);
                record.J475Conc = ParseDouble(parts[18 + offset]);
                record.J218Conc = parts.Length > 19 + offset ? ParseDouble(parts[19 + offset]) : 0.0;

                return record;
            }
            catch
            {
                return null;
            }
        }

        public async Task<List<GammaRayRecord>> ReadGammaRayFileAsync(Stream stream)
        {
            var records = new List<GammaRayRecord>();
            using var reader = new StreamReader(stream, leaveOpen: true);
            string? line;
            while ((line = await reader.ReadLineAsync()) != null)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var parts = line.Split((char[])[' ', '\t', ',', ';'], StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 2) continue;
                if (!double.TryParse(parts[0], NumberStyles.Any, CultureInfo.InvariantCulture, out double depth)) continue;
                if (!double.TryParse(parts[1], NumberStyles.Any, CultureInfo.InvariantCulture, out double gr)) continue;
                records.Add(new GammaRayRecord { DepthM = depth, GammaRayApi = gr });
            }
            return records;
        }

        private static double ParseDouble(string value)
        {
            if (double.TryParse(value, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out double result))
                return result;
            return 0.0;
        }
    }
}
