import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Counter } from './counter';

describe('Counter', () => {
  let component: Counter;
  let fixture: ComponentFixture<Counter>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Counter],
    }).compileComponents();

    fixture = TestBed.createComponent(Counter);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should initialize count to 0', () => {
    expect(component.count).toBe(0);
  });

  it('should increment count', () => {
    component.increment();
    expect(component.count).toBe(1);
  });

  it('should decrement count', () => {
    component.decrement();
    expect(component.count).toBe(-1);
  });

  it('should reset count to 0', () => {
    component.increment();
    component.reset();
    expect(component.count).toBe(0);
  });

  it('should display the initial count in the template', () => {
    const heading = fixture.nativeElement.querySelector('h1');

    expect(heading.textContent.trim()).toBe('0');
  });

  it('should increment count when increment button is clicked', () => {
    const buttons = fixture.nativeElement.querySelectorAll('button');

    buttons[0].click();
    fixture.detectChanges();

    expect(component.count).toBe(1);
    expect(fixture.nativeElement.querySelector('h1').textContent.trim()).toBe('1');
  });

  it('should decrement count when decrement button is clicked', () => {
    const buttons = fixture.nativeElement.querySelectorAll('button');

    buttons[1].click();
    fixture.detectChanges();

    expect(component.count).toBe(-1);
    expect(fixture.nativeElement.querySelector('h1').textContent.trim()).toBe('-1');
  });

  it('should reset count when reset button is clicked', () => {
    component.count = 5;
    fixture.detectChanges();

    const buttons = fixture.nativeElement.querySelectorAll('button');

    buttons[2].click();
    fixture.detectChanges();

    expect(component.count).toBe(0);
    expect(fixture.nativeElement.querySelector('h1').textContent.trim()).toBe('0');
  });
});
