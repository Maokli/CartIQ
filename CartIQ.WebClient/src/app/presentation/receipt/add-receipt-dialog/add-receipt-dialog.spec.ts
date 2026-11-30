import { ComponentFixture, TestBed } from '@angular/core/testing';

import { AddReceiptDialog } from './add-receipt-dialog';

describe('AddReceiptDialog', () => {
  let component: AddReceiptDialog;
  let fixture: ComponentFixture<AddReceiptDialog>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AddReceiptDialog],
    }).compileComponents();

    fixture = TestBed.createComponent(AddReceiptDialog);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
