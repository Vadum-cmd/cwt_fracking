export interface FileInfoDto {
  name: string;
  recordCount: number;
  firstTime: string | null;
  lastTime: string | null;
}

export interface UploadResponse {
  sessionId: string;
  uploadedFiles: { name: string; recordCount: number }[];
  totalFiles: number;
}

export interface FileListResponse {
  files: FileInfoDto[];
}

export interface WellDataRecordDto {
  time: string;
  trPress: number;
  anPress: number;
  bhPress: number;
  slurRate: number;
  cfldRate: number;
  propCon: number;
  bhPropCon: number;
  netPress: number;
  tmtB600_3050: number | null;
  tmtProp: number;
  tmtCfld: number;
  tmtSlur: number;
  b525Conc: number;
  b534Conc: number;
  j604Conc: number;
  u028Conc: number;
  j627Conc: number;
  pcmGuarConc: number;
  j475Conc: number;
  j218Conc: number;
}

export interface DataResponse {
  fileName: string;
  totalRecords: number;
  page: number;
  pageSize: number;
  records: WellDataRecordDto[];
}

export interface DataInfo {
  recordCount: number;
  startTime: string;
  endTime: string;
  durationMinutes: number;
  fractureCount: number;
}

export interface GraphResponse {
  fileName: string;
  totalRecords: number;
  resampledCount: number;
  times: string[];
  series: Record<string, number[]>;
  fractureMoments: string[];
  dataInfo: DataInfo;
}

export interface AnalyzeFavorableResponse {
  favorableConditions: Record<string, number>;
  trainingFileCount: number;
  parameterCount: number;
}

export interface ResampledChartData {
  times: string[];
  trPress: number[];
  slurRate: number[];
}

export interface CompareResponse {
  fileName: string;
  breakdownsDarcy: string[];
  breakdownsTrend: string[];
  hausdorffDistanceSeconds: number | null;
  darcyCount: number;
  trendCount: number;
  resampledData: ResampledChartData;
}

// ── Breakdown Advanced ───────────────────────────────────────────────────────

export interface BreakdownPhaseDto {
  name: string;
  time: number;
  index: number;
}

export interface BreakdownEventDto {
  startIndex: number;
  endIndex: number;
  startTime: number;
  endTime: number;
  capacity: number;
  isTooSmall: boolean;
  isLarge: boolean;
}

export interface BreakdownAdvancedRequest {
  fileName: string;
  averageIntervalSlurryRate?: number;
  averageIntervalTreatingPressure?: number;
  propConMinThreshold?: number;
  volumeLeapsScanInterval?: number;
  wellBoreVolumeCoefficient?: number;
  outputVolumeBreakdownThreshold?: number;
  maxTimeoutBetweenBreakdowns?: number;
  rateAndPressureDerAverageInterval?: number;
  slurRateDerThreshold?: number;
  treatingPressureDerThreshold?: number;
  rateAndPressureAverageInterval?: number;
  averageRateBreakdownFilterThreshold?: number;
  averagePressureBreakdownFilterThreshold?: number;
  breakdownCapacityThreshold?: number;
  fppTimeInterval?: number;
  fppVolumePerSecondThreshold?: number;
  fppAveragePressureThreshold?: number;
  propantPumpingInterval?: number;
  propantPumpingRateThreshold?: number;
  perforationsDepth?: number;
  filtrationArea?: number;
  reservoirPressure?: number;
  fracturingFluidViscosity?: number;
  fracturingFluidDensity?: number;
  intervalAveragingPermeability?: number;
  permeabilityDerivativeAveragingInterval?: number;
  permeabilityDerivativeThreshold?: number;
  usePermeabilityModel?: boolean;
  applyFilters?: boolean;
}

export interface BreakdownAdvancedResponse {
  times: number[];
  treatingPressure: number[];
  slurryRate: number[];
  permeability: (number | null)[];
  permeabilitySmoothed: (number | null)[];
  deltaVTimes: number[];
  deltaVPressure: number[];
  deltaVInput: number[];
  deltaVOutput: number[];
  phases: BreakdownPhaseDto[];
  breakdowns: BreakdownEventDto[];
  log: string;
}

// ── Depth Shifting ───────────────────────────────────────────────────────────

export interface DepthShiftingRequest {
  sourceFileName: string;
  sourceParam?: string;
  targetFileName: string;
  targetParam?: string;
  betaMax?: number;
  betaDerivativeMax?: number;
  betaLocalHalfIntervalCount?: number;
  betaValueStepCount?: number;
  betaStep?: number;
  betaStepCount?: number;
  isReverse?: boolean;
  maxPoints?: number;
}

export interface DepthShiftingResponse {
  sourceX: number[];
  sourceY: number[];
  targetX: number[];
  targetY: number[];
  shiftedX: number[];
  betaX: number[];
  betaY: number[];
  betaDerivativeX: number[];
  betaDerivativeY: number[];
}

export interface GammaRayFileInfo {
  name: string;
  recordCount: number;
}

export interface GammaDataResponse {
  fileName: string;
  totalRecords: number;
  page: number;
  pageSize: number;
  records: { depthM: number; gammaRayApi: number }[];
}

// ── Formation Picking ────────────────────────────────────────────────────────

export interface FormationPickingRequest {
  sourceFileName: string;
  targetFileName: string;
  depthStepFt?: number;
  sigmaFt?: number;
  maxLagFt?: number;
  cuttingFt?: number;
  drawStep?: number;
}

export interface CorrelationPoint {
  sourceDepth: number;
  targetDepth: number;
  sourceGr: number;
  targetGr: number;
}

export interface FormationPickingResponse {
  sourceDepth: number[];
  sourceGr: number[];
  targetDepth: number[];
  targetGr: number[];
  shiftedDepth: number[];
  shiftedGr: number[];
  correlationLines: CorrelationPoint[];
  qualityX: number[];
  qualityY: number[];
}
