import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, map, throwError } from 'rxjs';
import type {
  Neighbourhood,
  NeighbourhoodOverview,
  HousingMetrics,
  AmenityCounts,
  DevelopmentMetrics,
  TrafficDisruption,
  ServiceRequestTrend,
  NeighbourhoodSummary,
  FreshnessMetadata,
  PersonalFitPreference,
  PersonalFitResult,
  ComparisonResult,
  DogBreedInfo,
  FacilityNoticeInfo,
} from '../../models/neighbourhood.model';

interface ApiResponse<T> {
  data: T;
  metadata: {
    generatedAtUtc: string;
    sources: Array<{
      name: string;
      datasetId: string;
      sourceUpdatedUtc: string;
      importedUtc: string;
    }>;
  };
}

@Injectable({ providedIn: 'root' })
export class ApiService {
  private http = inject(HttpClient);
  private baseUrl = '/api/v1';

  getNeighbourhoods(): Observable<Neighbourhood[]> {
    return this.http.get<ApiResponse<any[]>>(`${this.baseUrl}/neighbourhoods`).pipe(
      map(r => r.data.map(this.mapNeighbourhood)),
      catchError(() => this.publicError()),
    );
  }

  searchNeighbourhoods(query: string): Observable<Neighbourhood[]> {
    return this.http.get<ApiResponse<{ results: any[] }>>(`${this.baseUrl}/neighbourhoods/search?q=${query}`).pipe(
      map(r => r.data.results.map(this.mapNeighbourhood)),
      catchError(() => this.publicError()),
    );
  }

  getNeighbourhoodDetail(slug: string): Observable<NeighbourhoodOverview> {
    return this.http.get<ApiResponse<any>>(`${this.baseUrl}/neighbourhoods/${slug}`).pipe(
      map(r => this.mapOverview(r.data, r.metadata)),
      catchError(() => this.publicError()),
    );
  }

  getComparison(slugs: string[], priorities?: PersonalFitPreference): Observable<ComparisonResult> {
    return this.http.post<ApiResponse<any>>(`${this.baseUrl}/comparisons`, {
      neighbourhoodSlugs: slugs,
      priorities,
    }).pipe(
      map(r => r.data),
      catchError(() => this.publicError()),
    );
  }

  getDogBreeds(): Observable<DogBreedInfo[]> {
    return this.http.get<ApiResponse<DogBreedInfo[]>>(`${this.baseUrl}/pets/dog-breeds`).pipe(
      map(r => r.data),
      catchError(() => this.publicError()),
    );
  }

  getActiveNotices(): Observable<FacilityNoticeInfo[]> {
    return this.http.get<ApiResponse<FacilityNoticeInfo[]>>(`${this.baseUrl}/notices/active`).pipe(
      map(r => r.data),
      catchError(() => this.publicError()),
    );
  }

  private publicError(): Observable<never> {
    return throwError(() => new Error('We could not load this data right now.'));
  }

  private mapNeighbourhood(item: any): Neighbourhood {
    return {
      id: item.id,
      cityId: item.cityId,
      slug: item.slug,
      name: item.name,
      ward: item.ward,
      neighbourhoodType: item.neighbourhoodType,
      isResidential: item.isResidential,
      centroid: { lat: item.centroidLat, lng: item.centroidLng },
      description: item.description || '',
    };
  }

  private mapOverview(data: any, meta: any): NeighbourhoodOverview {
    return {
      neighbourhood: this.mapNeighbourhood(data),
      housing: {
        medianAssessedValue: data.housing?.medianAssessedValue ?? 0,
        lowerQuartileValue: data.housing?.lowerQuartileValue ?? 0,
        upperQuartileValue: data.housing?.upperQuartileValue ?? 0,
        medianYearBuilt: data.housing?.medianYearBuilt ?? null,
        garagePercentage: data.housing?.garagePercentage ?? null,
        singleDetachedPercentage: data.housing?.singleDetachedPercentage ?? null,
        rowHousePercentage: data.housing?.rowHousePercentage ?? null,
        apartmentPercentage: data.housing?.apartmentPercentage ?? null,
        residentialPropertyCount: data.housing?.residentialPropertyCount ?? 0,
        assessmentYear: data.housing?.assessmentYear ?? 2026,
        assessmentTrend: data.housing?.assessmentTrend ?? [],
      },
      amenities: {
        parks: data.amenities?.parks ?? 0,
        playgrounds: data.amenities?.playgrounds ?? 0,
        accessiblePlaygrounds: data.amenities?.accessiblePlaygrounds ?? 0,
        libraries: data.amenities?.libraries ?? 0,
        librariesNearby: data.amenities?.librariesNearby ?? 0,
        schools: data.amenities?.schools ?? 0,
        schoolsNearby: data.amenities?.schoolsNearby ?? 0,
        transitStops: data.amenities?.transitStops ?? 0,
        transitStopsPerSqKm: data.amenities?.transitStopsPerSqKm ?? 0,
        nearestLibraryKm: data.amenities?.nearestLibraryKm ?? null,
      },
      development: {
        buildingPermits12Months: data.development?.buildingPermits12Months ?? 0,
        buildingPermits24Months: data.development?.buildingPermits24Months ?? 0,
        developmentPermits12Months: data.development?.developmentPermits12Months ?? 0,
        unitsAdded12Months: data.development?.unitsAdded12Months ?? 0,
        monthlyTrend: [],
        trend: data.development?.trend ?? 'stable',
        topCategories: data.development?.topCategories ?? [],
      },
      disruptions: data.disruptions?.active?.map((d: any) => ({
        id: d.id,
        type: d.type,
        description: d.description,
        startDate: d.startDate,
        finishDate: d.finishDate,
        status: d.status,
        street: d.street,
        activityType: d.activityType,
        lat: 0,
        lng: 0,
      })) ?? [],
      serviceRequests: data.serviceRequests?.trends ?? [],
      summary: {
        overview: data.summary?.overview ?? '',
        strengths: data.summary?.strengths ?? [],
        tradeoffs: data.summary?.tradeoffs ?? [],
        recentChanges: data.summary?.recentChanges ?? [],
        verificationItems: data.summary?.verificationItems ?? [],
        dataLimitations: data.summary?.dataLimitations ?? '',
      },
      percentiles: data.percentiles ?? {},
      freshness: {
        generatedAtUtc: meta.generatedAtUtc,
        sources: meta.sources || [],
      },
      recreation: data.recreation ? {
        facilityCount: data.recreation.facilityCount ?? 0,
        nearestMetres: data.recreation.nearestMetres ?? null,
        facilities: data.recreation.facilities ?? [],
      } : undefined,
      community: data.community ? {
        hallCount: data.community.hallCount ?? 0,
        nearestHallMetres: data.community.nearestHallMetres ?? null,
      } : undefined,
      familyAmenities: data.familyAmenities ? {
        sprayParks: data.familyAmenities.sprayParks ?? 0,
        outdoorPools: data.familyAmenities.outdoorPools ?? 0,
        sportsFields: data.familyAmenities.sportsFields ?? 0,
        tennisCourts: data.familyAmenities.tennisCourts ?? 0,
        greenShackInfo: data.familyAmenities.greenShackInfo ?? null,
      } : undefined,
      transit: data.transit ? {
        lrtStationCount: data.transit.lrtStationCount ?? 0,
        nearestLrtMetres: data.transit.nearestLrtMetres ?? null,
        busStopCount: data.transit.busStopCount ?? 0,
        routesNearby: data.transit.routesNearby ?? 0,
        serviceInfo: data.transit.serviceInfo ?? null,
      } : undefined,
      cycling: data.cycling ? {
        bikeRouteLengthKm: data.cycling.bikeRouteLengthKm ?? 0,
        nearestRouteMetres: data.cycling.nearestRouteMetres ?? null,
        statusSummary: data.cycling.statusSummary ?? 'No data available',
      } : undefined,
      greenSpace: data.greenSpace ? {
        treeCount: data.greenSpace.treeCount ?? 0,
        treesPerSqKm: data.greenSpace.treesPerSqKm ?? 0,
        naturalizedAreaPct: data.greenSpace.naturalizedAreaPct ?? 0,
        limitations: data.greenSpace.limitations ?? '',
      } : undefined,
      accessibility: data.accessibility ? {
        accessiblePlaygrounds: data.accessibility.accessiblePlaygrounds ?? 0,
        accessibleAmenities: data.accessibility.accessibleAmenities ?? 0,
        washroomCount: data.accessibility.washroomCount ?? 0,
        hoursInfo: data.accessibility.hoursInfo ?? null,
      } : undefined,
      winter: data.winter ? {
        activeSnowRoutes: data.winter.activeSnowRoutes ?? 0,
        statusSummary: data.winter.statusSummary ?? null,
        lastUpdated: data.winter.lastUpdated ?? null,
      } : undefined,
      pets: data.pets ? {
        licensedDogs: data.pets.licensedDogs ?? 0,
        licensedCats: data.pets.licensedCats ?? 0,
        dogsPerThousand: data.pets.dogsPerThousand ?? 0,
        catsPerThousand: data.pets.catsPerThousand ?? 0,
        offLeashCount: data.pets.offLeashCount ?? 0,
        nearestOffLeashMetres: data.pets.nearestOffLeashMetres ?? null,
      } : undefined,
    };
  }
}
