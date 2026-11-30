import { ComponentFixture, TestBed } from '@angular/core/testing';
import { StudentDetails } from './student-details';

describe('StudentDetails', () => {
  let component: StudentDetails;
  let fixture: ComponentFixture<StudentDetails>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [StudentDetails],
    }).compileComponents();

    fixture = TestBed.createComponent(StudentDetails);
    component = fixture.componentInstance;

    component.student = {
      id: 101,
      name: 'Arun',
      department: 'CSE',
    };

    fixture.detectChanges();

    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should receive student data through Input', () => {
    expect(component.student).toEqual({
      id: 101,
      name: 'Arun',
      department: 'CSE',
    });
  });

  it('should display student details in the template', () => {
    const element: HTMLElement = fixture.nativeElement;

    expect(element.textContent).toContain('101');
    expect(element.textContent).toContain('Arun');
    expect(element.textContent).toContain('CSE');
  });

  it('should emit selected student when selectStudent is called', () => {
    let emittedStudent: any;

    component.studentSelected.subscribe((student) => {
      emittedStudent = student;
    });

    component.selectStudent();

    expect(emittedStudent).toEqual({
      id: 101,
      name: 'Arun',
      department: 'CSE',
    });
  });

  it('should emit student when Select Student button is clicked', () => {
    spyOn(component.studentSelected, 'emit');

    const button: HTMLButtonElement = fixture.nativeElement.querySelector('button');

    button.click();

    expect(component.studentSelected.emit).toHaveBeenCalledWith(component.student);
  });
});
