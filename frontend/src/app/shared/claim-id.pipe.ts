import { Pipe, PipeTransform } from '@angular/core';

/**
 * A short form of the claim's id, for people to read and quote. It is only for display:
 * links and API calls still use the full id, because two claims could share the short one.
 */
@Pipe({ name: 'claimId' })
export class ClaimIdPipe implements PipeTransform {
  transform(id: string): string {
    return id.slice(0, 8).toUpperCase();
  }
}
