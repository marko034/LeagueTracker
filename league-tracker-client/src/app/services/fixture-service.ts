import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../environments/environment';
import { FixtureOptions, FixturePreview, GenerateFixturesResult } from '../models/fixtures';

@Injectable({ providedIn: 'root' })
export class FixtureService {
  private http = inject(HttpClient);
  private apiUrl = `${environment.apiBaseUrl}/api/Fixtures`;

  preview(options: FixtureOptions) {
    return this.http.post<FixturePreview>(`${this.apiUrl}/preview`, options);
  }

  generate(options: FixtureOptions) {
    return this.http.post<GenerateFixturesResult>(`${this.apiUrl}/generate`, options);
  }
}