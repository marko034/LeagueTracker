import { TestBed } from '@angular/core/testing';

import { AdminFeedbackService } from './admin-feedback';

describe('AdminFeedbackService', () => {
  let service: AdminFeedbackService;

  beforeEach(() => {
    TestBed.configureTestingModule({});
    service = TestBed.inject(AdminFeedbackService);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });
});
