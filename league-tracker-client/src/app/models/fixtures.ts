export interface FixtureOptions {
  seasonId: number;
  startDate: string;
  daysBetweenRounds: number;
  doubleRoundRobin: boolean;
  replaceExisting: boolean;
}

export interface FixtureMatch {
  homeTeamId: number;
  homeTeamName: string;
  awayTeamId: number;
  awayTeamName: string;
}

export interface FixtureRound {
  round: number;
  date: string;
  byeTeamName: string | null;
  matches: FixtureMatch[];
}

export interface FixturePreview {
  teamCount: number;
  roundCount: number;
  matchCount: number;
  existingScheduledMatches: number;
  hasPlayedMatches: boolean;
  rounds: FixtureRound[];
}

export interface GenerateFixturesResult {
  matchesCreated: number;
  matchesReplaced: number;
}