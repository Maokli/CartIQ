// add-receipt-dialog.ts
import { Component, inject, signal } from '@angular/core';
import { NgIcon, provideIcons } from '@ng-icons/core';
import { lucideCircleAlert } from '@ng-icons/lucide';
import { BrnDialogRef } from '@spartan-ng/brain/dialog';
import { HlmAlertImports } from '@spartan-ng/helm/alert';
import { HlmButtonImports } from '@spartan-ng/helm/button';
import { HlmDialogImports } from '@spartan-ng/helm/dialog';
import { HlmInputImports } from '@spartan-ng/helm/input';
import { HlmLabelImports } from '@spartan-ng/helm/label';
import { HlmSpinnerImports } from '@spartan-ng/helm/spinner';
import { finalize } from 'rxjs';
import { FileUploadUseCase } from '@domain/useCases/fileUpload.usecase';
import { FileUploadRepositoryImpl } from '@data/fileUpload/repositories/fileUpload.repository.impl';
import { FileUploadUseCaseImpl } from '@data/fileUpload/useCases/fileUpload.usecase.impl';
import { FileUploadRepository } from '@domain/repositories/fileUpload.repository';
import { UploadedReceipt } from '@domain/models/fileUpload/uploadedReceipt';

@Component({
  selector: 'app-add-receipt-dialog',
  imports: [
    NgIcon,
    ...HlmDialogImports,
    ...HlmButtonImports,
    ...HlmInputImports,
    ...HlmLabelImports,
    ...HlmAlertImports,
    ...HlmSpinnerImports,
  ],
  providers: [
    provideIcons({ lucideCircleAlert }),
    { provide: FileUploadRepository, useClass: FileUploadRepositoryImpl },
    { provide: FileUploadUseCase, useClass: FileUploadUseCaseImpl },
  ],
  templateUrl: './add-receipt-dialog.html',
})
export class AddReceiptDialog {
  private readonly dialogRef = inject<BrnDialogRef<UploadedReceipt | null>>(BrnDialogRef);
  private readonly FileUploadUseCase = inject(FileUploadUseCase);

  file = signal<File | null>(null);
  uploading = signal(false);
  error = signal<string | null>(null);

  onFileChange(e: Event) {
    const input = e.target as HTMLInputElement;
    this.file.set(input.files?.[0] ?? null);
    this.error.set(null);
  }

  submit() {
    const file = this.file();
    if (!file || this.uploading()) return;

    this.uploading.set(true);
    this.error.set(null);

    this.FileUploadUseCase
      .uploadReceipt(file)
      .pipe(finalize(() => this.uploading.set(false)))
      .subscribe({
        next: (id) => this.dialogRef.close({ id, fileName: file.name, contentType: file.type }),
        error: (err) => this.error.set(err?.message ?? 'Upload failed. Please try again.'),
      });
  }

  cancel() {
    this.dialogRef.close(null);
  }
}
