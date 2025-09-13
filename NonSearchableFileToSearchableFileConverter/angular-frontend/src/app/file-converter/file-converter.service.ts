import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

@Injectable({ providedIn: 'root' })
export class FileConverterService {
  private apiFileUrl = 'https://localhost:7238/api/PdfConverter/convert-files';
  private apiFolderUrl = 'https://localhost:7238/api/FileConversion/convert';
  constructor(private http: HttpClient) {}


  uploadFile(files: File[]): Observable<any> {
    const formData = new FormData();
    files.forEach(file => formData.append('files', file));
    return this.http.post(this.apiFileUrl, formData);
  }

  uploadAndConvertFile(formData: FormData): Observable<any> {
    // Adjust the API endpoint if needed for file upload
    return this.http.post(this.apiFileUrl, formData);
  }

  convertFolder(folderPaths: string[]): Observable<any> {
    // Adjust the API endpoint if needed for folder conversion
    return this.http.post(this.apiFolderUrl, { folderPaths });
  }
}
