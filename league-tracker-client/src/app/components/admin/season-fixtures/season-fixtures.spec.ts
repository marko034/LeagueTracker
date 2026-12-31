import { ComponentFixture, TestBed } from '@angular/core/testing';

import { SeasonFixtures } from './season-fixtures';

describe('SeasonFixtures', () => {
  let component: SeasonFixtures;
  let fixture: ComponentFixture<SeasonFixtures>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [SeasonFixtures],
    }).compileComponents();

    fixture = TestBed.createComponent(SeasonFixtures);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('seasonId', 1);
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
