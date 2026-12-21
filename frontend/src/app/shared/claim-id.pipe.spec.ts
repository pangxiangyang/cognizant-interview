import { ClaimIdPipe } from './claim-id.pipe';

describe('ClaimIdPipe', () => {
  it('shortens the id to something a person can read out', () => {
    expect(new ClaimIdPipe().transform('a7b6f5d5-5fa9-45e6-b099-8ad0da2da5e5')).toBe('A7B6F5D5');
  });
});
