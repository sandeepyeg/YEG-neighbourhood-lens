import { Component, AfterViewInit, OnDestroy, Input, Output, EventEmitter, ElementRef, viewChild } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import maplibregl from 'maplibre-gl';

@Component({
  selector: 'app-neighbourhood-map',
  template: `<div #mapContainer class="map-container"></div>`,
  styles: [`
    .map-container {
      width: 100%;
      height: 100%;
      min-height: 400px;
    }
  `]
})
export class NeighbourhoodMapComponent implements AfterViewInit, OnDestroy {
  private mapContainer = viewChild.required<ElementRef<HTMLDivElement>>('mapContainer');
  private map?: maplibregl.Map;
  private geoJsonLoaded = false;

  @Input() selectedSlug: string | null = null;
  @Output() neighbourhoodClick = new EventEmitter<string>();

  constructor(private http: HttpClient) {}

  ngAfterViewInit(): void {
    this.initMap();
  }

  ngOnDestroy(): void {
    this.map?.remove();
  }

  private initMap(): void {
    this.map = new maplibregl.Map({
      container: this.mapContainer().nativeElement,
      style: {
        version: 8,
        sources: {
          osm: {
            type: 'raster',
            tiles: ['https://tile.openstreetmap.org/{z}/{x}/{y}.png'],
            tileSize: 256,
            attribution: '© <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors',
          },
        },
        layers: [
          {
            id: 'osm-tiles',
            type: 'raster',
            source: 'osm',
            minzoom: 0,
            maxzoom: 19,
          },
        ],
      },
      center: [-113.4938, 53.5461],
      zoom: 11,
    });

    this.map.addControl(new maplibregl.NavigationControl(), 'top-right');
    this.map.addControl(new maplibregl.AttributionControl({ compact: true }), 'bottom-right');

    this.map.on('load', () => this.loadBoundaries());
  }

  private loadBoundaries(): void {
    this.http.get<any>('/api/v1/map/neighbourhoods').subscribe({
      next: (data) => {
        if (!this.map) return;
        this.map.addSource('neighbourhoods', {
          type: 'geojson',
          data,
        });
        this.map.addLayer({
          id: 'neighbourhood-fill',
          type: 'fill',
          source: 'neighbourhoods',
          paint: {
            'fill-color': '#1a9eaa',
            'fill-opacity': 0.08,
          },
        });
        this.map.addLayer({
          id: 'neighbourhood-outline',
          type: 'line',
          source: 'neighbourhoods',
          paint: {
            'line-color': '#006d77',
            'line-width': 1,
            'line-opacity': 0.5,
          },
        });
        this.map.addLayer({
          id: 'neighbourhood-labels',
          type: 'symbol',
          source: 'neighbourhoods',
          layout: {
            'text-field': ['get', 'name'],
            'text-size': 11,
            'text-font': ['Open Sans Regular'],
          },
          paint: {
            'text-color': '#10232c',
            'text-halo-color': '#ffffff',
            'text-halo-width': 1,
          },
          minzoom: 12,
        });
        this.map.on('click', 'neighbourhood-fill', (e) => {
          if (e.features?.[0]?.properties?.['slug']) {
            this.neighbourhoodClick.emit(e.features[0].properties['slug']);
          }
        });
        this.map.on('mouseenter', 'neighbourhood-fill', () => {
          if (this.map) this.map.getCanvas().style.cursor = 'pointer';
        });
        this.map.on('mouseleave', 'neighbourhood-fill', () => {
          if (this.map) this.map.getCanvas().style.cursor = '';
        });
        this.geoJsonLoaded = true;
      },
    });
  }

  flyTo(center: [number, number], zoom = 14): void {
    this.map?.flyTo({ center, zoom, duration: 1200 });
  }
}
