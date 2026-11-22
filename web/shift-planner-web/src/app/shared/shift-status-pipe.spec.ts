import { ShiftStatusPipe } from './shift-status-pipe';

describe('ShiftStatusPipe', () => {
  const pipe = new ShiftStatusPipe();

  it('should translate known statuses', () => {
    expect(pipe.transform('Draft')).toBe('Чернетка');
    expect(pipe.transform('Published')).toBe('Опубліковано');
    expect(pipe.transform('Cancelled')).toBe('Скасовано');
  });

  it('should keep unknown value and show dash for empty value', () => {
    expect(pipe.transform('Archived')).toBe('Archived');
    expect(pipe.transform(null)).toBe('—');
  });
});
