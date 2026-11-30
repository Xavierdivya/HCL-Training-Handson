import { TestBed } from '@angular/core/testing';
import { StudentService } from './student';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';

describe('StudentService', () => {
  let service: StudentService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [StudentService, provideHttpClientTesting()],
    });

    service = TestBed.inject(StudentService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should return all students', () => {
    const students = service.getStudents();

    expect(students.length).toBe(3);
    expect(students[0].name).toBe('Arun');
  });

  it('should return student count', () => {
    const count = service.getStudentCount();

    expect(count).toBe(3);
  });

  it('should return student name asynchronously', async () => {
    const name = await service.getStudentAsync();

    expect(name).toBe('Arun');
  });

  // promise success test case
  it('should return student when ID exists', async () => {
    const student = await service.getStudentByIdAsync(101);

    expect(student.name).toBe('Arun');
  });

  // promise failure test case
  it('should reject when student does not exist', async () => {
    await expectAsync(service.getStudentByIdAsync(999)).toBeRejectedWith('Student not found');
  });

  // observable test case
  it('should return students using Observable', (done) => {
    service.getStudentsObservable().subscribe((students) => {
      expect(students.length).toBe(3);
      expect(students[0].name).toBe('Arun');

      done();
    });
  });

  it('should fetch students from API', () => {
    const mockUsers = [
      { id: 1, name: 'Leanne Graham' },
      { id: 2, name: 'Ervin Howell' },
    ];

    service.getStudentsFromApi().subscribe((users) => {
      expect(users.length).toBe(2);
      expect(users[0].name).toBe('Leanne Graham');
    });

    const req = httpMock.expectOne('https://jsonplaceholder.typicode.com/users');

    expect(req.request.method).toBe('GET');

    req.flush(mockUsers);
  });

  it('should add a student using POST', () => {
    const newStudent = {
      name: 'Sakthi',
      email: 'sakthi@test.com',
    };

    service.addStudent(newStudent).subscribe((response) => {
      expect(response.name).toBe('Sakthi');
    });

    const req = httpMock.expectOne('https://jsonplaceholder.typicode.com/users');

    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(newStudent);

    req.flush({
      id: 11,
      name: 'Sakthi',
      email: 'sakthi@test.com',
    });
  });

  it('should handle HTTP error response', () => {
    let errorResponse: any;

    service.getStudentsFromApi().subscribe({
      next: () => fail('Expected an error, not students'),
      error: (error) => {
        errorResponse = error;
      },
    });

    const req = httpMock.expectOne('https://jsonplaceholder.typicode.com/users');

    req.flush('Students not found', {
      status: 404,
      statusText: 'Not Found',
    });

    expect(errorResponse.status).toBe(404);
    expect(errorResponse.statusText).toBe('Not Found');
  });

  it('should delete a student using DELETE', () => {
    const studentId = 1;

    service.deleteStudent(studentId).subscribe((response) => {
      expect(response).toBeNull();
    });

    const req = httpMock.expectOne(`https://jsonplaceholder.typicode.com/users/${studentId}`);
    expect(req.request.method).toBe('DELETE');

    req.flush(null);
  });

  it('should update a student using PUT', () => {
    const studentId = 1;

    const updatedStudent = {
      name: 'name Updated',
      email: 'name.updated@test.com',
    };

    service.updateStudent(studentId, updatedStudent).subscribe((response) => {
      expect(response.name).toBe('name Updated');
      expect(response.email).toBe('name.updated@test.com');
    });

    const req = httpMock.expectOne(`https://jsonplaceholder.typicode.com/users/${studentId}`);

    expect(req.request.method).toBe('PUT');
    expect(req.request.body).toEqual(updatedStudent);

    req.flush({
      id: studentId,
      ...updatedStudent,
    });
  });

  it('should patch a student and verify the complete HTTP response', () => {
    const studentId = 1;

    const updatedData = {
      name: 'name Updated',
    };

    service.patchStudent(studentId, updatedData).subscribe((response) => {
      // Verify response body
      expect(response.body?.name).toBe('name Updated');

      // Verify HTTP status code
      expect(response.status).toBe(200);

      // Verify HTTP status text
      expect(response.statusText).toBe('OK');
    });

    const req = httpMock.expectOne(`https://jsonplaceholder.typicode.com/users/${studentId}`);

    // Verify HTTP method
    expect(req.request.method).toBe('PATCH');

    // Verify request body
    expect(req.request.body).toEqual(updatedData);

    // Send fake complete HTTP response
    req.flush(
      {
        id: studentId,
        ...updatedData,
      },
      {
        status: 200,
        statusText: 'OK',
      },
    );
  });
});
