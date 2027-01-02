import { InrPaisePipe } from './inr-paise.pipe';

describe('InrPaisePipe', () => {
  const pipe = new InrPaisePipe();

  it('formats integer paise using Indian rupee notation', () => {
    expect(pipe.transform(123456)).toContain('₹');
    expect(pipe.transform(123456)).toContain('1,234.56');
  });

  it('does not format non-safe or absent values', () => {
    expect(pipe.transform(null)).toBeNull();
    expect(pipe.transform(Number.MAX_SAFE_INTEGER + 1)).toBeNull();
  });
});
