import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../environments/environment';
import { ResultMatch, RoundSummary } from '../models/results';

@Injectable({ providedIn: 'root' })
export class ResultsService {
  private http = inject(HttpClient);
  private apiUrl = `${environment.apiBaseUrl}/api/Results`;

  getRounds(seasonId: number) {
    return this.http.get<RoundSummary[]>(`${this.apiUrl}/rounds?seasonId=${seasonId}`);
  }

  getRound(seasonId: number, round: number) {
    return this.http.get<ResultMatch[]>(`${this.apiUrl}?seasonId=${seasonId}&round=${round}`);
  }
}