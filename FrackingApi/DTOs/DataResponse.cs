namespace FrackingApi.DTOs
{
    public record WellDataRecordDto(
        string Time,
        double TrPress,
        double AnPress,
        double BhPress,
        double SlurRate,
        double CfldRate,
        double PropCon,
        double BhPropCon,
        double NetPress,
        double? TmtB600_3050,
        double TmtProp,
        double TmtCfld,
        double TmtSlur,
        double B525Conc,
        double B534Conc,
        double J604Conc,
        double U028Conc,
        double J627Conc,
        double PcmGuarConc,
        double J475Conc,
        double J218Conc
    );

    public record DataResponse(
        string FileName,
        int TotalRecords,
        int Page,
        int PageSize,
        List<WellDataRecordDto> Records
    );
}
