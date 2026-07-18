import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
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
    );
  }

  searchNeighbourhoods(query: string): Observable<Neighbourhood[]> {
    return this.http.get<ApiResponse<{ results: any[] }>>(`${this.baseUrl}/neighbourhoods/search?q=${query}`).pipe(
      map(r => r.data.results.map(this.mapNeighbourhood)),
    );
  }

  getNeighbourhoodDetail(slug: string): Observable<NeighbourhoodOverview> {
    return this.http.get<ApiResponse<any>>(`${this.baseUrl}/neighbourhoods/${slug}`).pipe(
      map(r => this.mapOverview(r.data, r.metadata)),
    );
  }

  getComparison(slugs: string[], priorities?: PersonalFitPreference): Observable<ComparisonResult> {
    return this.http.post<ApiResponse<any>>(`${this.baseUrl}/comparisons`, {
      neighbourhoodSlugs: slugs,
      priorities,
    }).pipe(map(r => r.data));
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
        medianYearBuilt: data.housing?.medianYearBuilt ?? 0,
        garagePercentage: data.housing?.garagePercentage ?? 0,
        singleDetachedPercentage: data.housing?.singleDetachedPercentage ?? 0,
        rowHousePercentage: data.housing?.rowHousePercentage ?? 0,
        apartmentPercentage: data.housing?.apartmentPercentage ?? 0,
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
    };
  }
}
