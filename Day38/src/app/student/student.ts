import { Component, inject } from '@angular/core';
import { StudentDetails } from '../student-details/student-details';
import { StudentService } from '../services/student';

@Component({
  imports: [StudentDetails],
  selector: 'app-student',
  styleUrl: './student.css',
  templateUrl: './student.html',
})
export class Student {
  private studentService = inject(StudentService);

  students: any[] = [];

  data = {
    id: 101,
    name: 'Arun',
    department: 'CSE',
  };

  selectedStudent: any;

  ngOnInit() {
    this.students = this.studentService.getStudents();
  }

  onStudentSelected(student: any) {
    this.selectedStudent = student;
  }
}
