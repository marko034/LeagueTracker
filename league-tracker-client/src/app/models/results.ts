export interface RoundSummary {
  round: number;
  matches: number;
  withResult: number;
}

export interface PlayerRef {
  id: number;
  name: string;
}

export interface ResultSet {
  setNumber: number;
  homeScore: number;
  awayScore: number;
}

export interface ResultGame {
  id: number;
  type: 'Singles' | 'Doubles';
  homePlayers: PlayerRef[];
  awayPlayers: PlayerRef[];
  sets: ResultSet[];
  homeSetsWon: number;
  awaySetsWon: number;
  homeWon: boolean;
  awayWon: boolean;
}

export interface ResultMatch {
  id: number;
  round: number;
  scheduledAt: string;
  status: string;
  homeTeamId: number;
  homeTeamName: string;
  homeTeamLogoUrl: string | null;
  awayTeamId: number;
  awayTeamName: string;
  awayTeamLogoUrl: string | null;
  homeScore: number | null;
  awayScore: number | null;
  games: ResultGame[];
}