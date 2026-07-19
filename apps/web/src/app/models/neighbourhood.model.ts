export interface Neighbourhood {
  id: string;
  cityId: string;
  slug: string;
  name: string;
  ward: string;
  neighbourhoodType: string;
  isResidential: boolean;
  centroid: { lat: number; lng: number };
  description: string;
}

export interface HousingMetrics {
  medianAssessedValue: number;
  lowerQuartileValue: number;
  upperQuartileValue: number;
  medianYearBuilt: number | null;
  garagePercentage: number | null;
  singleDetachedPercentage: number | null;
  rowHousePercentage: number | null;
  apartmentPercentage: number | null;
  residentialPropertyCount: number;
  assessmentYear: number;
  assessmentTrend: AssessmentYearPoint[];
}

export interface AssessmentYearPoint {
  year: number;
  medianValue: number;
}

export interface AmenityCounts {
  parks: number;
  playgrounds: number;
  accessiblePlaygrounds: number;
  libraries: number;
  librariesNearby: number;
  schools: number;
  schoolsNearby: number;
  transitStops: number;
  transitStopsPerSqKm: number;
  nearestLibraryKm: number | null;
}

export interface DevelopmentMetrics {
  buildingPermits12Months: number;
  buildingPermits24Months: number;
  developmentPermits12Months: number;
  unitsAdded12Months: number;
  monthlyTrend: MonthlyPermitCount[];
  trend: 'increasing' | 'stable' | 'decreasing';
  topCategories: string[];
}

export interface MonthlyPermitCount {
  month: string;
  building: number;
  development: number;
}

export interface TrafficDisruption {
  id: string;
  type: string;
  description: string;
  startDate: string;
  finishDate: string | null;
  status: string;
  street: string;
  activityType: string;
  lat: number;
  lng: number;
}

export interface ServiceRequestTrend {
  category: string;
  requestCount: number;
  requestsPerThousand: number;
  cityAveragePerThousand: number;
  trend12Months: MonthlyRequestCount[];
}

export interface MonthlyRequestCount {
  month: string;
  count: number;
}

export interface NeighbourhoodSummary {
  overview: string;
  strengths: string[];
  tradeoffs: string[];
  recentChanges: string[];
  verificationItems: string[];
  dataLimitations: string;
}

export interface DataSource {
  name: string;
  datasetId: string;
  sourceUpdatedUtc: string;
  importedUtc: string;
}

export interface FreshnessMetadata {
  generatedAtUtc: string;
  sources: DataSource[];
}

export interface MetricBlock {
  label: string;
  value: string;
  unit?: string;
  explanation: string;
  percentile?: number;
  source: DataSource;
  semanticColor?: string;
}

export interface PersonalFitPreference {
  parks: number;
  transit: number;
  newerHousing: number;
  assessmentRange: number;
  lowDisruption: number;
  communityAmenities: number;
  developmentActivity: number;
}

export interface PersonalFitResult {
  score: number;
  breakdown: PersonalFitBreakdownItem[];
}

export interface PersonalFitBreakdownItem {
  label: string;
  metricValue: number;
  percentile: number;
  adjustedValue: number;
  weight: number;
  contribution: number;
}

export interface ComparisonResult {
  neighbourhoods: NeighbourhoodComparison[];
  categories: ComparisonCategory[];
  priorities: PersonalFitPreference | null;
}

export interface NeighbourhoodComparison {
  slug: string;
  name: string;
  personalFitScore: number | null;
}

export interface ComparisonCategory {
  name: string;
  metrics: ComparisonMetric[];
}

export interface ComparisonMetric {
  label: string;
  values: Record<string, string | number | null>;
  percentiles?: Record<string, number>;
  winnerForPreference?: string;
}

export interface NeighbourhoodOverview {
  neighbourhood: Neighbourhood;
  housing: HousingMetrics;
  amenities: AmenityCounts;
  development: DevelopmentMetrics;
  disruptions: TrafficDisruption[];
  serviceRequests: ServiceRequestTrend[];
  summary: NeighbourhoodSummary;
  percentiles: Record<string, number>;
  freshness: FreshnessMetadata;
}

export interface GeoJSONFeature {
  type: 'Feature';
  geometry: Record<string, unknown>;
  properties: Record<string, unknown>;
}

export interface GeoJSONFeatureCollection {
  type: 'FeatureCollection';
  features: GeoJSONFeature[];
}
