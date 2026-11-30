import { ComponentFixture, TestBed } from '@angular/core/testing';

import { EditReceiptDialog } from './edit-receipt-dialog';

describe('EditReceiptDialog', () => {
  let component: EditReceiptDialog;
  let fixture: ComponentFixture<EditReceiptDialog>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [EditReceiptDialog],
    }).compileComponents();

    fixture = TestBed.createComponent(EditReceiptDialog);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
