import { Component, AfterViewInit, OnDestroy, Input, Output, EventEmitter, ElementRef, viewChild, signal } from '@angular/core';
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

  @Input() selectedSlug: string | null = null;
  @Output() neighbourhoodClick = new EventEmitter<string>();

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
  }

  flyTo(center: [number, number], zoom = 14): void {
    this.map?.flyTo({ center, zoom, duration: 1200 });
  }
}
