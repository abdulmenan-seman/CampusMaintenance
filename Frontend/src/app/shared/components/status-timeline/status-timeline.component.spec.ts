import { ComponentFixture, TestBed } from '@angular/core/testing';
import { StatusTimelineComponent } from './status-timeline.component';

describe('StatusTimelineComponent', () => {
  let component: StatusTimelineComponent;
  let fixture: ComponentFixture<StatusTimelineComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [StatusTimelineComponent],
    }).compileComponents();

    fixture = TestBed.createComponent(StatusTimelineComponent);
    component = fixture.componentInstance;
  });

  it('should create and render initial Submitted stage', () => {
    fixture.componentRef.setInput('currentStatus', 'Submitted');
    fixture.componentRef.setInput('createdAt', '2026-11-20T10:00:00Z');
    fixture.componentRef.setInput('history', []);
    fixture.detectChanges();

    expect(component).toBeTruthy();
    expect(component.currentStageIndex()).toBe(0);
    expect(component.stages()[0].isActive).toBe(true);
    expect(component.stages()[0].isCompleted).toBe(false);
  });

  it('should mark prior stages completed when InProgress', () => {
    fixture.componentRef.setInput('currentStatus', 'InProgress');
    fixture.componentRef.setInput('createdAt', '2026-11-20T10:00:00Z');
    fixture.componentRef.setInput('history', []);
    fixture.detectChanges();

    expect(component.currentStageIndex()).toBe(3);
    expect(component.stages()[0].isCompleted).toBe(true); // Submitted
    expect(component.stages()[1].isCompleted).toBe(true); // Approved
    expect(component.stages()[2].isCompleted).toBe(true); // Assigned
    expect(component.stages()[3].isActive).toBe(true);    // InProgress
  });

  it('should highlight on-hold state when status is OnHold', () => {
    fixture.componentRef.setInput('currentStatus', 'OnHold');
    fixture.componentRef.setInput('createdAt', '2026-11-20T10:00:00Z');
    fixture.detectChanges();

    expect(component.isOnHold()).toBe(true);
    const inProgressStage = component.stages().find(s => s.id === 'InProgress');
    expect(inProgressStage?.isSpecial).toBe('on-hold');
  });

  it('should format history events with respective icons and badge classes', () => {
    fixture.componentRef.setInput('currentStatus', 'InProgress');
    fixture.componentRef.setInput('history', [
      {
        id: 'h-1',
        ticketId: 't-1',
        eventType: 'Submitted',
        createdAtUtc: '2026-11-20T10:00:00Z',
      },
      {
        id: 'h-2',
        ticketId: 't-1',
        eventType: 'CentralSupportRequested',
        description: 'Need master electrician',
        createdAtUtc: '2026-11-20T11:00:00Z',
      },
      {
        id: 'h-3',
        ticketId: 't-1',
        eventType: 'Assigned',
        changedByName: 'Admin Sarah',
        createdAtUtc: '2026-11-20T12:00:00Z',
      },
    ]);
    fixture.detectChanges();

    const events = component.formattedEvents();
    expect(events.length).toBe(3);
    expect(events[0].title).toBe('Ticket Submitted');
    expect(events[1].icon).toBe('🤝');
    expect(events[1].note).toBe('Need master electrician');
    expect(events[2].icon).toBe('👤');
    expect(events[2].actor).toBe('Admin Sarah');
  });
});
