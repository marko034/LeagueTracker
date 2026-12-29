import { DatePipe } from '@angular/common';
import { Component, effect, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ResultMatch, RoundSummary } from '../../models/results';
import { MediaUrlPipe } from '../../pipes/media-url';
import { MatchHub } from '../../services/match-hub';
import { ResultsService } from '../../services/results';
import { SeasonService } from '../../services/season';

@Component({
  selector: 'app-results',
  imports: [DatePipe, RouterLink, MediaUrlPipe],
  templateUrl: './results.html',
  styleUrl: './results.scss'
})
export class Results {
  private resultsService = inject(ResultsService);
  private seasonService = inject(SeasonService);
  private matchHub = inject(MatchHub);

  rounds = signal<RoundSummary[]>([]);
  selectedRound = signal<number | null>(null);
  matches = signal<ResultMatch[]>([]);
  expanded = signal<ReadonlySet<number>>(new Set());
  loading = signal(false);

  statusLabels: Record<string, string> = {
    InProgress: 'U toku',
    AwaitingVerification: 'Čeka potvrdu',
    Verified: 'Potvrđen',
    Disputed: 'Osporen'
  };

  // Brojači zahteva: ako stigne zakasneli odgovor za staru sezonu ili kolo, odbacuje se
  private roundsRequest = 0;
  private matchesRequest = 0;

  constructor() {
    // sezona se promenila ili je stigao događaj uživo: ponovo učitaj spisak kola
    effect(() => {
      const seasonId = this.seasonService.selectedId();
      void this.matchHub.matchUpdated();

      if (seasonId) {
        this.loadRounds(seasonId);
      }
    });

    // kolo, sezona ili događaj uživo: ponovo učitaj mečeve izabranog kola
    effect(() => {
      const seasonId = this.seasonService.selectedId();
      const round = this.selectedRound();
      void this.matchHub.matchUpdated();

      if (seasonId && round) {
        this.loadMatches(seasonId, round);
      }
    });
  }

  selectRound(round: number) {
    this.selectedRound.set(round);
    this.expanded.set(new Set());
  }

  step(delta: number) {
    const rounds = this.rounds();
    const index = rounds.findIndex(r => r.round === this.selectedRound());
    const target = rounds[index + delta];

    if (target) {
      this.selectRound(target.round);
    }
  }

  canStep(delta: number): boolean {
    const rounds = this.rounds();
    const index = rounds.findIndex(r => r.round === this.selectedRound());
    return index + delta >= 0 && index + delta < rounds.length;
  }

  toggle(matchId: number) {
    this.expanded.update(current => {
      const next = new Set(current);

      if (next.has(matchId)) {
        next.delete(matchId);
      } else {
        next.add(matchId);
      }

      return next;
    });
  }

  isExpanded(matchId: number): boolean {
    return this.expanded().has(matchId);
  }

  // Zvaničan rezultat, a dok meč traje (nema ga još) privremeni, izbrojan iz partija
  score(match: ResultMatch): { home: number; away: number } {
    if (match.homeScore !== null && match.awayScore !== null) {
      return { home: match.homeScore, away: match.awayScore };
    }

    return {
      home: match.games.filter(g => g.homeWon).length,
      away: match.games.filter(g => g.awayWon).length
    };
  }

  private loadRounds(seasonId: number) {
    const request = ++this.roundsRequest;

    this.resultsService.getRounds(seasonId).subscribe(rounds => {
      if (request !== this.roundsRequest) {
        return;
      }

      this.rounds.set(rounds);

      const current = this.selectedRound();
      const stillExists = current !== null && rounds.some(r => r.round === current);

      if (!stillExists) {
        // podrazumevano: poslednje kolo koje ima rezultate
        this.selectedRound.set(rounds.length > 0 ? rounds[rounds.length - 1].round : null);
        this.expanded.set(new Set());
      }

      if (rounds.length === 0) {
        this.matches.set([]);
      }
    });
  }

  private loadMatches(seasonId: number, round: number) {
    const request = ++this.matchesRequest;
    this.loading.set(true);

    this.resultsService.getRound(seasonId, round).subscribe({
      next: matches => {
        if (request !== this.matchesRequest) {
          return;
        }

        this.matches.set(matches);
        this.loading.set(false);
      },
      error: () => {
        if (request === this.matchesRequest) {
          this.loading.set(false);
        }
      }
    });
  }
}