import { Component, EventEmitter, Input, Output } from '@angular/core';

@Component({
  imports: [],
  selector: 'app-student-details',
  styleUrl: './student-details.css',
  templateUrl: './student-details.html',
})
export class StudentDetails {
  @Input() student: any;

  @Output() studentSelected = new EventEmitter<any>();

  selectStudent() {
    this.studentSelected.emit(this.student);
  }
  
}
