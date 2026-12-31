import { TestBed } from '@angular/core/testing';
import { vi } from 'vitest';

vi.mock('@microsoft/signalr', () => {
  const connection = {
    state: 0,
    on: vi.fn(),
    start: vi.fn().mockResolvedValue(undefined),
    onreconnected: vi.fn(),
    invoke: vi.fn().mockResolvedValue(undefined),
  };

  class HubConnectionBuilder {
    withUrl = vi.fn().mockReturnThis();
    withAutomaticReconnect = vi.fn().mockReturnThis();
    build = vi.fn().mockReturnValue(connection);
  }

  return {
    HubConnectionState: { Connected: 1, Disconnected: 0 },
    HubConnectionBuilder,
  };
});

import { MatchHub } from './match-hub';

describe('MatchHub', () => {
  let service: MatchHub;

  beforeEach(() => {
    TestBed.configureTestingModule({});
    service = TestBed.inject(MatchHub);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });
});
