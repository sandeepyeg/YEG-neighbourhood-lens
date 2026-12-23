import type {
  Neighbourhood,
  HousingMetrics,
  AmenityCounts,
  DevelopmentMetrics,
  TrafficDisruption,
  ServiceRequestTrend,
  NeighbourhoodSummary,
  FreshnessMetadata,
  NeighbourhoodOverview,
} from '../../models/neighbourhood.model';

const jan2026 = '2026-01-15T00:00:00Z';
const july2026 = '2026-07-15T00:00:00Z';

const currentSource = {
  name: 'Property Assessment Data (Current Calendar Year)',
  datasetId: 'q7d6-ambg',
  sourceUpdatedUtc: '2026-07-11T00:00:00Z',
  importedUtc: '2026-07-14T02:00:00Z',
};

const parksSource = {
  name: 'Parks',
  datasetId: 'gdd9-eqv9',
  sourceUpdatedUtc: '2026-07-11T00:00:00Z',
  importedUtc: '2026-07-14T02:00:00Z',
};

const playgroundsSource = {
  name: 'Playgrounds',
  datasetId: '9nqb-w48x',
  sourceUpdatedUtc: '2026-07-11T00:00:00Z',
  importedUtc: '2026-07-14T02:00:00Z',
};

const permitsSource = {
  name: 'General Building Permits',
  datasetId: '24uj-dj8v',
  sourceUpdatedUtc: '2026-07-18T00:00:00Z',
  importedUtc: '2026-07-18T04:00:00Z',
};

const devPermitsSource = {
  name: 'Development Permits',
  datasetId: '2ccn-pwtu',
  sourceUpdatedUtc: '2026-07-18T00:00:00Z',
  importedUtc: '2026-07-18T04:00:00Z',
};

const disruptionsSource = {
  name: 'Traffic Disruptions',
  datasetId: 'k4tx-5k8p',
  sourceUpdatedUtc: '2026-07-18T00:00:00Z',
  importedUtc: '2026-07-18T04:00:00Z',
};

const s311Source = {
  name: '311 Requests',
  datasetId: 'q7ua-agfg',
  sourceUpdatedUtc: '2026-07-18T00:00:00Z',
  importedUtc: '2026-07-18T04:00:00Z',
};

const schoolsSource = {
  name: 'Edmonton Public School Board (EPSB) School Locations',
  datasetId: '996c-239n',
  sourceUpdatedUtc: '2026-04-20T00:00:00Z',
  importedUtc: '2026-04-22T00:00:00Z',
};

const transitSource = {
  name: 'ETS Bus Stops',
  datasetId: 'bubb-yjc9',
  sourceUpdatedUtc: '2026-04-18T00:00:00Z',
  importedUtc: '2026-04-20T00:00:00Z',
};

const librariesSource = {
  name: 'Public Libraries',
  datasetId: 'jn25-zspi',
  sourceUpdatedUtc: '2026-07-14T00:00:00Z',
  importedUtc: '2026-07-16T00:00:00Z',
};

export const neighbourhoodFixtures: Neighbourhood[] = [
  {
    id: 'n1',
    cityId: '6610',
    slug: 'summerside',
    name: 'Summerside',
    ward: 'Karhiio',
    neighbourhoodType: 'Residential',
    isResidential: true,
    centroid: { lat: 53.415, lng: -113.456 },
    description:
      'Summerside is a lake community in southwest Edmonton developed in the 2000s, featuring a private resident lake and predominantly single-family homes.',
  },
  {
    id: 'n2',
    cityId: '6480',
    slug: 'windermere',
    name: 'Windermere',
    ward: 'pihêsiwin',
    neighbourhoodType: 'Residential',
    isResidential: true,
    centroid: { lat: 53.442, lng: -113.618 },
    description:
      'Windermere is a master-planned community in southwest Edmonton bordering the North Saskatchewan River, with a mix of housing types and significant commercial development.',
  },
  {
    id: 'n3',
    cityId: '5450',
    slug: 'garneau',
    name: 'Garneau',
    ward: 'papastew',
    neighbourhoodType: 'Residential',
    isResidential: true,
    centroid: { lat: 53.521, lng: -113.516 },
    description:
      'Garneau is one of Edmonton\'s oldest neighbourhoods, just south of the University of Alberta, known for tree-lined streets, character homes, and the vibrant Whyte Avenue district.',
  },
  {
    id: 'n4',
    cityId: '7700',
    slug: 'wihkwentowin',
    name: 'Wîhkwêntôwin',
    ward: 'O-day\'min',
    neighbourhoodType: 'Residential',
    isResidential: true,
    centroid: { lat: 53.544, lng: -113.515 },
    description:
      'Wîhkwêntôwin (formerly Oliver) is Edmonton\'s most densely populated neighbourhood, located immediately west of downtown with a mix of high-rises, walk-up apartments, and historic homes.',
  },
  {
    id: 'n5',
    cityId: '4700',
    slug: 'laurel',
    name: 'Laurel',
    ward: 'Sspomitapi',
    neighbourhoodType: 'Residential',
    isResidential: true,
    centroid: { lat: 53.435, lng: -113.381 },
    description:
      'Laurel is an active, newer neighbourhood in southeast Edmonton, developed from the mid-2010s onward, known for its ponds, pathways, and family-oriented design.',
  },
];

export const housingFixtures: Record<string, HousingMetrics> = {
  summerside: {
    medianAssessedValue: 488000,
    lowerQuartileValue: 432000,
    upperQuartileValue: 565000,
    medianYearBuilt: 2011,
    garagePercentage: 94,
    singleDetachedPercentage: 78,
    rowHousePercentage: 14,
    apartmentPercentage: 8,
    residentialPropertyCount: 2145,
    assessmentYear: 2026,
    assessmentTrend: [
      { year: 2023, medianValue: 425000 },
      { year: 2024, medianValue: 452000 },
      { year: 2025, medianValue: 472000 },
      { year: 2026, medianValue: 488000 },
    ],
  },
  windermere: {
    medianAssessedValue: 565000,
    lowerQuartileValue: 475000,
    upperQuartileValue: 720000,
    medianYearBuilt: 2015,
    garagePercentage: 91,
    singleDetachedPercentage: 62,
    rowHousePercentage: 22,
    apartmentPercentage: 16,
    residentialPropertyCount: 3870,
    assessmentYear: 2026,
    assessmentTrend: [
      { year: 2023, medianValue: 495000 },
      { year: 2024, medianValue: 524000 },
      { year: 2025, medianValue: 548000 },
      { year: 2026, medianValue: 565000 },
    ],
  },
  garneau: {
    medianAssessedValue: 412000,
    lowerQuartileValue: 318000,
    upperQuartileValue: 590000,
    medianYearBuilt: 1962,
    garagePercentage: 45,
    singleDetachedPercentage: 28,
    rowHousePercentage: 8,
    apartmentPercentage: 64,
    residentialPropertyCount: 3280,
    assessmentYear: 2026,
    assessmentTrend: [
      { year: 2023, medianValue: 388000 },
      { year: 2024, medianValue: 395000 },
      { year: 2025, medianValue: 405000 },
      { year: 2026, medianValue: 412000 },
    ],
  },
  wihkwentowin: {
    medianAssessedValue: 198000,
    lowerQuartileValue: 162000,
    upperQuartileValue: 285000,
    medianYearBuilt: 1978,
    garagePercentage: 28,
    singleDetachedPercentage: 4,
    rowHousePercentage: 3,
    apartmentPercentage: 93,
    residentialPropertyCount: 12400,
    assessmentYear: 2026,
    assessmentTrend: [
      { year: 2023, medianValue: 182000 },
      { year: 2024, medianValue: 188000 },
      { year: 2025, medianValue: 193000 },
      { year: 2026, medianValue: 198000 },
    ],
  },
  laurel: {
    medianAssessedValue: 442000,
    lowerQuartileValue: 395000,
    upperQuartileValue: 510000,
    medianYearBuilt: 2019,
    garagePercentage: 96,
    singleDetachedPercentage: 72,
    rowHousePercentage: 18,
    apartmentPercentage: 10,
    residentialPropertyCount: 1640,
    assessmentYear: 2026,
    assessmentTrend: [
      { year: 2023, medianValue: 410000 },
      { year: 2024, medianValue: 425000 },
      { year: 2025, medianValue: 435000 },
      { year: 2026, medianValue: 442000 },
    ],
  },
};

export const amenitiesFixtures: Record<string, AmenityCounts> = {
  summerside: {
    parks: 6,
    playgrounds: 8,
    accessiblePlaygrounds: 2,
    libraries: 0,
    librariesNearby: 1,
    schools: 1,
    schoolsNearby: 3,
    transitStops: 42,
    transitStopsPerSqKm: 14.2,
    nearestLibraryKm: 3.2,
  },
  windermere: {
    parks: 12,
    playgrounds: 15,
    accessiblePlaygrounds: 5,
    libraries: 1,
    librariesNearby: 1,
    schools: 4,
    schoolsNearby: 2,
    transitStops: 68,
    transitStopsPerSqKm: 11.8,
    nearestLibraryKm: 0.8,
  },
  garneau: {
    parks: 8,
    playgrounds: 5,
    accessiblePlaygrounds: 2,
    libraries: 1,
    librariesNearby: 3,
    schools: 2,
    schoolsNearby: 6,
    transitStops: 124,
    transitStopsPerSqKm: 48.2,
    nearestLibraryKm: 0.3,
  },
  wihkwentowin: {
    parks: 10,
    playgrounds: 7,
    accessiblePlaygrounds: 3,
    libraries: 1,
    librariesNearby: 2,
    schools: 3,
    schoolsNearby: 4,
    transitStops: 186,
    transitStopsPerSqKm: 62.4,
    nearestLibraryKm: 0.2,
  },
  laurel: {
    parks: 10,
    playgrounds: 12,
    accessiblePlaygrounds: 3,
    libraries: 0,
    librariesNearby: 1,
    schools: 2,
    schoolsNearby: 4,
    transitStops: 28,
    transitStopsPerSqKm: 9.8,
    nearestLibraryKm: 2.7,
  },
};

export const developmentFixtures: Record<string, DevelopmentMetrics> = {
  summerside: {
    buildingPermits12Months: 48,
    buildingPermits24Months: 110,
    developmentPermits12Months: 36,
    unitsAdded12Months: 24,
    monthlyTrend: [
      { month: jan2026, building: 4, development: 3 },
      { month: july2026, building: 5, development: 2 },
    ],
    trend: 'stable',
    topCategories: ['Residential New', 'Residential Alteration', 'Accessory Building'],
  },
  windermere: {
    buildingPermits12Months: 142,
    buildingPermits24Months: 310,
    developmentPermits12Months: 88,
    unitsAdded12Months: 210,
    monthlyTrend: [
      { month: jan2026, building: 12, development: 8 },
      { month: july2026, building: 14, development: 9 },
    ],
    trend: 'increasing',
    topCategories: ['Residential New', 'Commercial New', 'Multi-Family'],
  },
  garneau: {
    buildingPermits12Months: 36,
    buildingPermits24Months: 82,
    developmentPermits12Months: 22,
    unitsAdded12Months: 8,
    monthlyTrend: [
      { month: jan2026, building: 3, development: 2 },
      { month: july2026, building: 2, development: 1 },
    ],
    trend: 'stable',
    topCategories: ['Residential Alteration', 'Residential New', 'Demolition'],
  },
  wihkwentowin: {
    buildingPermits12Months: 65,
    buildingPermits24Months: 148,
    developmentPermits12Months: 42,
    unitsAdded12Months: 320,
    monthlyTrend: [
      { month: jan2026, building: 6, development: 4 },
      { month: july2026, building: 7, development: 5 },
    ],
    trend: 'increasing',
    topCategories: ['Multi-Family', 'Residential Alteration', 'Commercial Alteration'],
  },
  laurel: {
    buildingPermits12Months: 82,
    buildingPermits24Months: 195,
    developmentPermits12Months: 48,
    unitsAdded12Months: 62,
    monthlyTrend: [
      { month: jan2026, building: 8, development: 4 },
      { month: july2026, building: 6, development: 3 },
    ],
    trend: 'decreasing',
    topCategories: ['Residential New', 'Residential Alteration', 'Accessory Building'],
  },
};

export const disruptionsFixtures: Record<string, TrafficDisruption[]> = {
  summerside: [
    {
      id: 'd1',
      type: 'Road Closure',
      description: 'Utility repair on Summerside Drive',
      startDate: '2026-07-10T00:00:00Z',
      finishDate: '2026-07-25T00:00:00Z',
      status: 'Active',
      street: 'Summerside Drive',
      activityType: 'Construction',
      lat: 53.415,
      lng: -113.456,
    },
  ],
  windermere: [
    {
      id: 'd2',
      type: 'Lane Closure',
      description: 'Road widening on Terwillegar Drive',
      startDate: '2026-06-01T00:00:00Z',
      finishDate: '2026-09-30T00:00:00Z',
      status: 'Active',
      street: 'Terwillegar Drive',
      activityType: 'Construction',
      lat: 53.442,
      lng: -113.618,
    },
    {
      id: 'd3',
      type: 'Detour',
      description: 'Windermere Boulevard intersection improvements',
      startDate: '2026-07-05T00:00:00Z',
      finishDate: '2026-08-15T00:00:00Z',
      status: 'Active',
      street: 'Windermere Boulevard',
      activityType: 'Construction',
      lat: 53.44,
      lng: -113.62,
    },
  ],
  garneau: [
    {
      id: 'd4',
      type: 'Lane Closure',
      description: 'LRT construction along 112 Street',
      startDate: '2026-03-01T00:00:00Z',
      finishDate: '2026-12-31T00:00:00Z',
      status: 'Active',
      street: '112 Street NW',
      activityType: 'Construction',
      lat: 53.522,
      lng: -113.523,
    },
  ],
  wihkwentowin: [
    {
      id: 'd5',
      type: 'Road Closure',
      description: 'Major utility upgrade on Jasper Avenue',
      startDate: '2026-05-01T00:00:00Z',
      finishDate: '2026-10-01T00:00:00Z',
      status: 'Active',
      street: 'Jasper Avenue NW',
      activityType: 'Construction',
      lat: 53.543,
      lng: -113.51,
    },
    {
      id: 'd6',
      type: 'Lane Closure',
      description: 'Building construction staging area',
      startDate: '2026-06-15T00:00:00Z',
      finishDate: '2027-06-15T00:00:00Z',
      status: 'Active',
      street: '103 Avenue NW',
      activityType: 'Construction',
      lat: 53.545,
      lng: -113.518,
    },
  ],
  laurel: [
    {
      id: 'd7',
      type: 'Lane Closure',
      description: 'Sewer connection work',
      startDate: '2026-07-12T00:00:00Z',
      finishDate: '2026-07-22T00:00:00Z',
      status: 'Active',
      street: 'Laurel Boulevard',
      activityType: 'Construction',
      lat: 53.434,
      lng: -113.38,
    },
  ],
};

export const serviceRequestFixtures: Record<string, ServiceRequestTrend[]> = {
  summerside: [
    {
      category: 'Road Maintenance',
      requestCount: 42,
      requestsPerThousand: 19.6,
      cityAveragePerThousand: 22.4,
      trend12Months: [
        { month: jan2026, count: 3 },
        { month: july2026, count: 4 },
      ],
    },
    {
      category: 'Snow and Ice Control',
      requestCount: 28,
      requestsPerThousand: 13.0,
      cityAveragePerThousand: 16.2,
      trend12Months: [],
    },
    {
      category: 'Parks Maintenance',
      requestCount: 15,
      requestsPerThousand: 7.0,
      cityAveragePerThousand: 8.5,
      trend12Months: [],
    },
  ],
  windermere: [
    {
      category: 'Road Maintenance',
      requestCount: 68,
      requestsPerThousand: 17.6,
      cityAveragePerThousand: 22.4,
      trend12Months: [
        { month: jan2026, count: 6 },
        { month: july2026, count: 5 },
      ],
    },
    {
      category: 'Snow and Ice Control',
      requestCount: 48,
      requestsPerThousand: 12.4,
      cityAveragePerThousand: 16.2,
      trend12Months: [],
    },
    {
      category: 'Traffic Signals',
      requestCount: 32,
      requestsPerThousand: 8.3,
      cityAveragePerThousand: 7.1,
      trend12Months: [],
    },
  ],
  garneau: [
    {
      category: 'Waste Management',
      requestCount: 55,
      requestsPerThousand: 16.8,
      cityAveragePerThousand: 13.2,
      trend12Months: [
        { month: jan2026, count: 5 },
        { month: july2026, count: 4 },
      ],
    },
    {
      category: 'Road Maintenance',
      requestCount: 48,
      requestsPerThousand: 14.6,
      cityAveragePerThousand: 22.4,
      trend12Months: [],
    },
    {
      category: 'Noise',
      requestCount: 38,
      requestsPerThousand: 11.6,
      cityAveragePerThousand: 8.8,
      trend12Months: [],
    },
  ],
  wihkwentowin: [
    {
      category: 'Waste Management',
      requestCount: 124,
      requestsPerThousand: 10.0,
      cityAveragePerThousand: 13.2,
      trend12Months: [
        { month: jan2026, count: 10 },
        { month: july2026, count: 11 },
      ],
    },
    {
      category: 'Noise',
      requestCount: 98,
      requestsPerThousand: 7.9,
      cityAveragePerThousand: 8.8,
      trend12Months: [],
    },
    {
      category: 'Public Parking Complaints',
      requestCount: 86,
      requestsPerThousand: 6.9,
      cityAveragePerThousand: 5.2,
      trend12Months: [],
    },
  ],
  laurel: [
    {
      category: 'Road Maintenance',
      requestCount: 18,
      requestsPerThousand: 11.0,
      cityAveragePerThousand: 22.4,
      trend12Months: [
        { month: jan2026, count: 2 },
        { month: july2026, count: 1 },
      ],
    },
    {
      category: 'Snow and Ice Control',
      requestCount: 14,
      requestsPerThousand: 8.5,
      cityAveragePerThousand: 16.2,
      trend12Months: [],
    },
    {
      category: 'Drainage',
      requestCount: 12,
      requestsPerThousand: 7.3,
      cityAveragePerThousand: 9.4,
      trend12Months: [],
    },
  ],
};

export const summaryFixtures: Record<string, NeighbourhoodSummary> = {
  summerside: {
    overview:
      'Summerside is a newer southwest lake community with predominantly single-family homes, moderate transit access, and stable development activity.',
    strengths: [
      'Private resident lake with beach access',
      'Predominantly newer housing (median 2011 build)',
      'Above-average garage availability (94%)',
      'Stable development with consistent new construction',
    ],
    tradeoffs: [
      'No library within the neighbourhood',
      'Limited transit compared to central neighbourhoods',
      'Higher median assessed value than city average',
    ],
    recentChanges: [
      'Assessment values increased approximately 15% over three years',
      'New playgrounds added to community amenity count',
      'Building permit activity remains steady',
    ],
    verificationItems: [
      'Confirm lake access fees and HOA requirements',
      'Verify school attendance boundaries with EPSB',
      'Check transit route frequency during off-peak hours',
    ],
    dataLimitations:
      'Assessment values represent City assessed values, not sale prices. School proximity does not guarantee attendance. Transit stop density reflects stop locations, not frequency of service.',
  },
  windermere: {
    overview:
      'Windermere is a rapidly growing master-planned community with diverse housing, strong amenities, and high development activity along the river valley.',
    strengths: [
      'Strong mix of housing types from apartments to estate homes',
      'On-site library and multiple schools',
      'River valley trail access',
      'Significant new unit construction indicates continued growth',
    ],
    tradeoffs: [
      'Highest median assessed values among southwest neighbourhoods',
      'Ongoing construction can mean active disruption',
      'Dependence on Anthony Henday and Terwillegar Drive for access',
    ],
    recentChanges: [
      '210 new residential units added in the past year',
      'New commercial development expanding neighbourhood amenities',
      'Road widening project on Terwillegar Drive active through 2026',
    ],
    verificationItems: [
      'Check construction timelines for active road projects',
      'Verify school availability and waitlists',
      'Confirm specific condo fees where applicable',
    ],
    dataLimitations:
      'Rapid development means permit counts may lag actual construction. Assessment values reflect City assessed values.',
  },
  garneau: {
    overview:
      'Garneau is a mature central neighbourhood with character, history, excellent transit, and proximity to the University and Whyte Avenue.',
    strengths: [
      'Excellent transit access with 48+ stops per square kilometre',
      'Walkable to University of Alberta and Whyte Avenue businesses',
      'Nearby library, schools, and river valley parks',
      'Diverse housing stock from century homes to modern condos',
    ],
    tradeoffs: [
      'Older housing stock — median year built 1962',
      'Higher proportion of apartments (64%)',
      'Above-average waste management and noise service requests',
    ],
    recentChanges: [
      'Ongoing LRT construction on 112 Street through end of 2026',
      'Modest assessment growth of approximately 2% per year',
    ],
    verificationItems: [
      'Check for any property-specific heritage designation',
      'Confirm parking availability for rental units',
      'LRT construction may affect specific streets — check disruption map',
    ],
    dataLimitations:
      'Service request volume may reflect higher population density and student rental turnover, not service quality. Older properties may have assessment values that differ significantly from market prices.',
  },
  wihkwentowin: {
    overview:
      'Wîhkwêntôwin is Edmonton\'s densest neighbourhood with unbeatable transit, diverse housing, and proximity to downtown, the river valley, and major amenities.',
    strengths: [
      'Highest transit density in Edmonton — 62+ stops per square kilometre',
      'Walkable to downtown, river valley, and Grandin LRT station',
      'Diverse housing options from historic walk-ups to modern towers',
      'Accessible playgrounds and abundant parks',
    ],
    tradeoffs: [
      '93% apartment/condo housing means limited detached options',
      'Lowest median assessed values in this comparison set',
      'Active construction from multiple high-rise projects',
    ],
    recentChanges: [
      '320 new residential units added — significant density increase',
      'Major utility work on Jasper Avenue through October 2026',
      'Neighbourhood name change from Oliver to Wîhkwêntôwin in 2024',
    ],
    verificationItems: [
      'Confirm condo fees and reserve fund status for specific buildings',
      'Check construction staging and noise impact for specific blocks',
      'Verify parking availability — many older buildings have limited parking',
    ],
    dataLimitations:
      'High proportion of rental units means assessment data primarily reflects condominium values rather than the full rental market. Noise complaints may reflect construction activity rather than permanent conditions.',
  },
  laurel: {
    overview:
      'Laurel is a newer southeast neighbourhood built for families, with abundant playgrounds, ponds, pathways, and newer housing stock at a more moderate price point.',
    strengths: [
      'Newest housing in this comparison — median year built 2019',
      'High garage availability (96%)',
      'Above-average number of playgrounds and parks',
      'Family-oriented design with connected pathway systems',
    ],
    tradeoffs: [
      'Lowest transit density among comparison neighbourhoods (9.8 stops/km²)',
      'No library within the neighbourhood',
      'Development activity is tapering as the neighbourhood approaches build-out',
    ],
    recentChanges: [
      'Building permit activity decreasing as construction winds down',
      'Assessment values growing moderately (approximately 3% year-over-year)',
    ],
    verificationItems: [
      'Confirm school availability — newer areas may have waitlists',
      'Check transit route coverage for specific commute needs',
      'Verify development status of remaining vacant parcels',
    ],
    dataLimitations:
      'As a newer neighbourhood, historical trend data is limited. Some amenities (schools, commercial) may still be under development.',
  },
};

export const freshnessFixtures: FreshnessMetadata = {
  generatedAtUtc: '2026-07-18T04:00:00Z',
  sources: [
    currentSource,
    parksSource,
    playgroundsSource,
    permitsSource,
    devPermitsSource,
    disruptionsSource,
    s311Source,
    schoolsSource,
    transitSource,
    librariesSource,
  ],
};

export const percentilesFixtures: Record<string, Record<string, number>> = {
  summerside: {
    parks: 0.42,
    playgrounds: 0.68,
    accessiblePlaygrounds: 0.55,
    transitStopsPerSqKm: 0.35,
    medianAssessedValue: 0.78,
    medianYearBuilt: 0.88,
    buildingPermits12Months: 0.52,
    activeDisruptions: 0.22,
    garagePercentage: 0.72,
    schools: 0.25,
    developmentActivity: 0.48,
    lowDisruption: 0.91,
    assessmentRange: 0.22,
  },
  windermere: {
    parks: 0.85,
    playgrounds: 0.92,
    accessiblePlaygrounds: 0.91,
    transitStopsPerSqKm: 0.28,
    medianAssessedValue: 0.92,
    medianYearBuilt: 0.94,
    buildingPermits12Months: 0.88,
    activeDisruptions: 0.45,
    garagePercentage: 0.65,
    schools: 0.75,
    developmentActivity: 0.92,
    lowDisruption: 0.55,
    assessmentRange: 0.08,
  },
  garneau: {
    parks: 0.65,
    playgrounds: 0.35,
    accessiblePlaygrounds: 0.48,
    transitStopsPerSqKm: 0.94,
    medianAssessedValue: 0.48,
    medianYearBuilt: 0.18,
    buildingPermits12Months: 0.32,
    activeDisruptions: 0.25,
    garagePercentage: 0.22,
    schools: 0.55,
    developmentActivity: 0.35,
    lowDisruption: 0.78,
    assessmentRange: 0.52,
  },
  wihkwentowin: {
    parks: 0.78,
    playgrounds: 0.52,
    accessiblePlaygrounds: 0.68,
    transitStopsPerSqKm: 0.98,
    medianAssessedValue: 0.08,
    medianYearBuilt: 0.42,
    buildingPermits12Months: 0.62,
    activeDisruptions: 0.48,
    garagePercentage: 0.12,
    schools: 0.48,
    developmentActivity: 0.78,
    lowDisruption: 0.45,
    assessmentRange: 0.85,
  },
  laurel: {
    parks: 0.75,
    playgrounds: 0.85,
    accessiblePlaygrounds: 0.72,
    transitStopsPerSqKm: 0.15,
    medianAssessedValue: 0.58,
    medianYearBuilt: 0.98,
    buildingPermits12Months: 0.72,
    activeDisruptions: 0.18,
    garagePercentage: 0.78,
    schools: 0.35,
    developmentActivity: 0.42,
    lowDisruption: 0.88,
    assessmentRange: 0.42,
  },
};

export function getNeighbourhoodOverview(slug: string): NeighbourhoodOverview | null {
  const neighbourhood = neighbourhoodFixtures.find((n) => n.slug === slug);
  if (!neighbourhood) return null;

  return {
    neighbourhood,
    housing: housingFixtures[slug],
    amenities: amenitiesFixtures[slug],
    development: developmentFixtures[slug],
    disruptions: disruptionsFixtures[slug] || [],
    serviceRequests: serviceRequestFixtures[slug] || [],
    summary: summaryFixtures[slug],
    percentiles: percentilesFixtures[slug] || {},
    freshness: freshnessFixtures,
  };
}

export function getAllNeighbourhoodOverviews(): NeighbourhoodOverview[] {
  return neighbourhoodFixtures
    .map((n) => getNeighbourhoodOverview(n.slug))
    .filter((o): o is NeighbourhoodOverview => o !== null);
}

export function getFeaturedComparisons(): { slug1: string; slug2: string; label: string }[] {
  return [
    { slug1: 'summerside', slug2: 'windermere', label: 'Summerside vs Windermere' },
    { slug1: 'wihkwentowin', slug2: 'garneau', label: 'Wîhkwêntôwin vs Garneau' },
    { slug1: 'laurel', slug2: 'summerside', label: 'Laurel vs Summerside' },
  ];
}
