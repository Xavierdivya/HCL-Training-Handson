import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Student } from './student';
import { Component, Input, Output, EventEmitter } from '@angular/core';
import { StudentDetails } from '../student-details/student-details';
import { By } from '@angular/platform-browser';
import { StudentService } from '../services/student';

@Component({
  selector: 'app-student-details',
  standalone: true,
  template: '',
})
class MockStudentDetails {
  @Input() student: any;
  @Output() studentSelected = new EventEmitter<any>();
}

describe('Student', () => {
  let studentServiceSpy: jasmine.SpyObj<StudentService>;

  const mockStudents = [
    { id: 201, name: 'Mock Arun', department: 'CSE' },
    { id: 202, name: 'Mock Kumar', department: 'ECE' },
  ];

  let component: Student;
  let fixture: ComponentFixture<Student>;

  beforeEach(async () => {
    studentServiceSpy = jasmine.createSpyObj<StudentService>('StudentService', ['getStudents']);

    studentServiceSpy.getStudents.and.returnValue(mockStudents);

    await TestBed.configureTestingModule({
      imports: [Student],
      providers: [{ provide: StudentService, useValue: studentServiceSpy }],
    })
      .overrideComponent(Student, {
        remove: {
          imports: [StudentDetails],
        },
        add: {
          imports: [MockStudentDetails],
        },
      })
      .compileComponents();

    fixture = TestBed.createComponent(Student);
    component = fixture.componentInstance;

    fixture.detectChanges();
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should receive selected student from child component', () => {
    const student = {
      id: 101,
      name: 'Arun',
      department: 'CSE',
    };
    component.onStudentSelected(student);
    expect(component.selectedStudent).toEqual(student);
  });

  it('should pass student data to child component', () => {
    const child = fixture.debugElement.query(By.directive(MockStudentDetails)).componentInstance;

    expect(child.student).toEqual(component.data);
  });

  it('should load students using mocked service', () => {
    expect(component.students).toEqual(mockStudents);

    expect(studentServiceSpy.getStudents).toHaveBeenCalled();
  });
});
