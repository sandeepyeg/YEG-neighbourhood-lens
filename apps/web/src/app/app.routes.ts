import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', loadComponent: () => import('./features/landing/landing-page.component').then(m => m.LandingPageComponent) },
  { path: 'explore', loadComponent: () => import('./features/explore/explore-page.component').then(m => m.ExplorePageComponent) },
  { path: 'neighbourhood/:slug', loadComponent: () => import('./features/neighbourhood/neighbourhood-page.component').then(m => m.NeighbourhoodPageComponent) },
  { path: 'compare', loadComponent: () => import('./features/compare/compare-page.component').then(m => m.ComparePageComponent) },
  { path: 'methodology', loadComponent: () => import('./features/methodology/methodology-page.component').then(m => m.MethodologyPageComponent) },
  { path: 'data-sources', loadComponent: () => import('./features/data-sources/data-sources-page.component').then(m => m.DataSourcesPageComponent) },
  { path: 'about', loadComponent: () => import('./features/about/about-page.component').then(m => m.AboutPageComponent) },
  { path: 'privacy', loadComponent: () => import('./features/privacy/privacy-page.component').then(m => m.PrivacyPageComponent) },
  { path: '**', loadComponent: () => import('./features/not-found/not-found-page.component').then(m => m.NotFoundPageComponent) },
];
