import { WeddingDatePipe } from './wedding-date.pipe';

describe('WeddingDatePipe', () => {
  const pipe = new WeddingDatePipe();

  it('keeps a date-only value on the wedding-local calendar day', () => {
    expect(pipe.transform('2027-02-14', 'Asia/Kolkata')).toContain('14');
  });

  it('returns null for invalid date input', () => {
    expect(pipe.transform('2027-02-30')).toBeNull();
    expect(pipe.transform('14-02-2027')).toBeNull();
  });
});
