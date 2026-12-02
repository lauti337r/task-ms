import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { AuthStore } from '../../core/auth-store';
import { DRAFT_STORAGE_KEY, DraftStore, NEW_TASK } from './draft-store';

describe('DraftStore', () => {
  const email = signal<string | null>('me@example.com');

  function createStore(): DraftStore {
    TestBed.configureTestingModule({ providers: [{ provide: AuthStore, useValue: { email } }] });
    return TestBed.inject(DraftStore);
  }

  beforeEach(() => {
    sessionStorage.clear();
    email.set('me@example.com');
  });

  it('returns the draft saved for a target', () => {
    const drafts = createStore();

    drafts.save(NEW_TASK, { title: 'Half-typed' });

    expect(drafts.get(NEW_TASK)).toEqual({ title: 'Half-typed' });
  });

  it('keeps the draft in sessionStorage so it survives the trip to the login page', () => {
    createStore().save('t1', { title: 'Edited' });

    TestBed.resetTestingModule();

    expect(createStore().get('t1')).toEqual({ title: 'Edited' });
  });

  it('returns nothing for another target', () => {
    const drafts = createStore();

    drafts.save('t1', { title: 'Edited' });

    expect(drafts.get(NEW_TASK)).toBeNull();
  });

  it("never shows one user's draft to another user of the same tab", () => {
    const drafts = createStore();
    drafts.save(NEW_TASK, { title: 'Private' });

    email.set('someone-else@example.com');

    expect(drafts.get(NEW_TASK)).toBeNull();
  });

  it('clear removes the draft', () => {
    const drafts = createStore();
    drafts.save(NEW_TASK, { title: 'Done with it' });

    drafts.clear();

    expect(drafts.get(NEW_TASK)).toBeNull();
  });

  it('ignores an unreadable stored value', () => {
    sessionStorage.setItem(DRAFT_STORAGE_KEY, '{not json');

    expect(createStore().get(NEW_TASK)).toBeNull();
  });
});
