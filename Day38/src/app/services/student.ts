import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable, of } from 'rxjs';

@Injectable({
  providedIn: 'root',
})
export class StudentService {
  constructor(private http: HttpClient) {}

  getStudents(): { id: number; name: string; department: string }[] {
    return [
      { id: 101, name: 'Arun', department: 'CSE' },
      { id: 102, name: 'Kumar', department: 'ECE' },
      { id: 103, name: 'Priya', department: 'IT' },
    ];
  }

  getStudentCount(): number {
    return this.getStudents().length;
  }

  getStudentAsync(): Promise<string> {
    return Promise.resolve('Arun');
  }

  getStudentByIdAsync(id: number): Promise<any> {
    if (id === 101) {
      return Promise.resolve({
        id: 101,
        name: 'Arun',
        department: 'CSE',
      });
    }

    return Promise.reject('Student not found');
  }

  getStudentsObservable(): Observable<any[]> {
    return of(this.getStudents());
  }

  getStudentsFromApi(): Observable<any[]> {
    return this.http.get<any[]>('https://jsonplaceholder.typicode.com/users');
  }

  addStudent(student: any): Observable<any> {
    return this.http.post<any>('https://jsonplaceholder.typicode.com/users', student);
  }

  deleteStudent(id: number): Observable<any> {
    return this.http.delete<any>(`https://jsonplaceholder.typicode.com/users/${id}`);
  }

  updateStudent(id: number, student: any): Observable<any> {
    return this.http.put<any>(`https://jsonplaceholder.typicode.com/users/${id}`, student);
  }

  patchStudent(id: number, student: any): Observable<any> {
    return this.http.patch<any>(`https://jsonplaceholder.typicode.com/users/${id}`, student, {
      observe: 'response',
    });
  }
}
