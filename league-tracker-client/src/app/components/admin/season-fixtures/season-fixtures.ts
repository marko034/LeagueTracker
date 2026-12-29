import { DatePipe } from '@angular/common';
import { Component, computed, effect, inject, input, numberAttribute, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { FixtureOptions, FixturePreview } from '../../../models/fixtures';
import { AdminFeedbackService } from '../../../services/admin-feedback';
import { FixtureService } from '../../../services/fixture-service';
import { DateTimePicker } from '../../shared/date-time-picker/date-time-picker';

@Component({
  selector: 'app-season-fixtures',
  imports: [ReactiveFormsModule, DatePipe, DateTimePicker],
  templateUrl: './season-fixtures.html',
  styleUrl: './season-fixtures.scss'
})
export class SeasonFixtures {
  private fixtureService = inject(FixtureService);
  private feedback = inject(AdminFeedbackService);
  private router = inject(Router);

  seasonId = input.required({ transform: numberAttribute });

  preview = signal<FixturePreview | null>(null);
  loading = signal(false);

  form = new FormGroup({
    startDate: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    daysBetweenRounds: new FormControl(7, {
      nonNullable: true,
      validators: [Validators.required, Validators.min(1), Validators.max(60)]
    }),
    doubleRoundRobin: new FormControl(false, { nonNullable: true })
  });

  // Van forme: potvrda zamene ne menja raspored, pa ne sme da poništi pregled
  replaceExisting = new FormControl(false, { nonNullable: true });
  private replace = toSignal(this.replaceExisting.valueChanges, { initialValue: false });

  canGenerate = computed(() => {
    const preview = this.preview();

    if (!preview || preview.hasPlayedMatches) {
      return false;
    }

    return preview.existingScheduledMatches === 0 || this.replace();
  });

  constructor() {
    // Svaka izmena podešavanja poništava pregled: ne pravi se raspored koji nije viđen
    this.form.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => this.preview.set(null));

    // Druga sezona: počni ispočetka
    effect(() => {
      this.seasonId();
      this.preview.set(null);
      this.replaceExisting.reset(false);
    });
  }

  showPreview() {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.loading.set(true);

    this.fixtureService.preview(this.options()).subscribe({
      next: preview => {
        this.preview.set(preview);
        this.loading.set(false);
      },
      error: err => {
        this.loading.set(false);
        this.feedback.error(err, 'Pregled rasporeda nije uspeo.');
      }
    });
  }

  generate() {
    const preview = this.preview();
    if (!preview || !this.canGenerate()) {
      return;
    }

    const message = preview.existingScheduledMatches > 0
      ? `Biće obrisano ${preview.existingScheduledMatches} zakazanih mečeva, a napravljeno ${preview.matchCount} novih u ${preview.roundCount} kola. Nastaviti?`
      : `Napraviti ${preview.matchCount} mečeva u ${preview.roundCount} kola?`;

    if (!confirm(message)) {
      return;
    }

    this.loading.set(true);

    this.fixtureService.generate(this.options()).subscribe({
      next: result => {
        this.loading.set(false);
        this.preview.set(null);

        // Poruka se prikazuje tek posle navigacije, jer je navigacija briše
        this.router.navigate(['/admin/sezona', this.seasonId(), 'mecevi']).then(() =>
          this.feedback.success(`Napravljeno mečeva: ${result.matchesCreated}.`));
      },
      error: err => {
        this.loading.set(false);
        this.feedback.error(err, 'Pravljenje rasporeda nije uspelo.');
      }
    });
  }

  private options(): FixtureOptions {
    const value = this.form.getRawValue();

    return {
      seasonId: this.seasonId(),
      startDate: value.startDate,
      daysBetweenRounds: Number(value.daysBetweenRounds),
      doubleRoundRobin: value.doubleRoundRobin,
      replaceExisting: this.replaceExisting.value
    };
  }
}