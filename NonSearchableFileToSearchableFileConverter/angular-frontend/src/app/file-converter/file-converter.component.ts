// ...existing code...

// ...existing code...
import { Component } from '@angular/core';
import { FileConverterService } from './file-converter.service';

@Component({
  selector: 'app-file-converter',
  templateUrl: './file-converter.component.html'
})
export class FileConverterComponent {
  activeTab: 'folder' | 'file' = 'folder';
  folderPath = '';
  selectedFile: File | null = null;
  isProcessing = false;
  result: any = null;
  errorMsg: string = '';

  constructor(private converterService: FileConverterService) {}


  folderPaths: string[] = ['']; // start with one empty input

  addPath() {
    this.folderPaths.push('');
  }

  removePath(index: number) {
    if (this.folderPaths.length > 1) {
      this.folderPaths.splice(index, 1);
    }
  }

 
  switchTab(tab: 'folder' | 'file') {
    this.activeTab = tab;
    this.result = null;
    this.errorMsg = '';
    this.selectedFile = null;
    this.folderPath = '';
  }
  selectedFiles: File[] = [];

 onFilesSelected(event: Event): void {
  const input = event.target as HTMLInputElement;
  if (!input.files || input.files.length === 0) {
    return;
  }

  const newFiles = Array.from(input.files);
  this.selectedFiles = [...this.selectedFiles, ...newFiles];

  // Reset other selections if needed
  this.folderPath = '';
  this.selectedFile = null;

  console.log("Files selected:", this.selectedFiles);
}

removeFile(file: File): void {
    this.selectedFiles = this.selectedFiles.filter(f => f !== file);
  }
  convertMultipleFiles() {
  console.log("Before upload, files:", this.selectedFiles);

  const filesToUpload = [...this.selectedFiles]; // clone
  this.result = null;
  this.errorMsg = '';
  this.isProcessing = true;

  if (filesToUpload.length === 0) {
    this.errorMsg = 'Please select files.';
    this.isProcessing = false;
    return;
  }

  this.converterService.uploadFile(filesToUpload).subscribe({
    next: (res) => {
      this.result = res;
      this.isProcessing = false;
    },
    error: (err) => {
      this.errorMsg = 'Error converting files.';
      this.isProcessing = false;
    }
  });
}

  // convertMultipleFiles() {
  //   debugger;
  //   // Keep already added files, do not reset selectedFiles
  //   console.log("Files selected: convert", this.selectedFiles);
  //   this.result = null;
  //   this.errorMsg = '';
  //   this.isProcessing = true;
  //   if (!this.selectedFiles || this.selectedFiles.length === 0) {
  //     this.errorMsg = 'Please select files.';
  //     this.isProcessing = false;
  //     return;
  //   }
  //   this.converterService.uploadFile(this.selectedFiles).subscribe({
  //     next: (res) => {
  //       this.result = res;
  //       this.isProcessing = false;
  //     },
  //     error: (err) => {
  //       this.errorMsg = 'Error converting files.';
  //       this.isProcessing = false;
  //     }
  //   });
  // }
  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    if (input.files && input.files.length > 0) {
      this.selectedFile = input.files[0];
      this.folderPath = input.files[0].name;
    }
  }

  convert() {
    debugger;
    this.result = null;
    this.errorMsg = '';
    this.isProcessing = true;
    if (this.activeTab === 'folder') {
    console.log('Converting paths:', this.folderPaths);

    // simulate async
    setTimeout(() => {
      this.isProcessing = false;
    }, 1000);
      if (!this.folderPaths || this.folderPaths.length === 0) {
        this.errorMsg = 'Please enter a folder path.';
        this.isProcessing = false;
        return;
      }
      this.converterService.convertFolder(this.folderPaths).subscribe({
        next: (res) => {
          this.result = res;
          this.isProcessing = false;
        },
        error: (err) => {
          this.errorMsg = 'Error converting folder.';
          this.isProcessing = false;
        }
      });
    } else if (this.activeTab === 'file') {
      if (!this.selectedFiles || this.selectedFiles.length === 0) {
        this.errorMsg = 'Please select a file.';
        this.isProcessing = false;
        return;
      }
     // this.selectedFiles = [this.selectedFile];
      this.converterService.uploadFile(this.selectedFiles).subscribe({
        next: (res) => {
          this.result = res;
          this.isProcessing = false;
        },
        error: (err) => {
          this.errorMsg = 'Error converting file.';
          this.isProcessing = false;
        }
      });
    }
  }

  reset() {
     this.folderPaths = [''];
    this.folderPath = '';
    this.selectedFile = null;
    this.result = null;
    this.errorMsg = '';
    this.isProcessing = false;
  }
}

