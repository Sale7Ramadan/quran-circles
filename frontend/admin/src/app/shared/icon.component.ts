import { Component, input } from '@angular/core';

const paths = {
  audit: 'M3 12a9 9 0 1 0 3-6.7L3 8m0-5v5h5m4-1v5l3 2',
  reports: 'M3 3v18h18M8 16v-4m5 4V6m5 10V9',
  book: 'M12 5C8 2 4 3 2 4v15c3-2 7-2 10 0 3-2 7-2 10 0V4c-3-1-7-2-10 1Zm0 0v14',
  circles: 'M8 4H4v4m12-4h4v4M4 16v4h4m8 0h4v-4M8 12a4 4 0 1 0 8 0 4 4 0 0 0-8 0Z',
  students: 'm2 9 10-5 10 5-10 5L2 9Zm4 3v5c4 3 8 3 12 0v-5m4-3v7',
  teachers:
    'M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2m3-14a4 4 0 1 0 8 0 4 4 0 0 0-8 0Zm12-2h5v12h-4',
  guardians:
    'M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2m3-14a4 4 0 1 0 8 0 4 4 0 0 0-8 0Zm11 0a3 3 0 0 1 0 6m1 3a4 4 0 0 1 4 4v2',
  mosque: 'M3 21V10l9-7 9 7v11M9 21v-7h6v7M1 21h22M5 5V2m14 3V2',
  settings: 'M4 6h16M4 12h16M4 18h16M8 3v6m8 0v6M9 15v6',
  admins: 'm12 3 8 3v6c0 5-8 9-8 9s-8-4-8-9V6l8-3Zm-4 9 3 3 5-6',
  grid: 'M3 3h7v7H3V3Zm11 0h7v7h-7V3ZM3 14h7v7H3v-7Zm11 0h7v7h-7v-7Z',
  arrow: 'M19 12H5m6-6-6 6 6 6',
  menu: 'M4 6h16M4 12h16M4 18h16',
  plus: 'M12 5v14M5 12h14',
  filter: 'M4 5h16l-6 7v6l-4 2v-8L4 5Z',
  check: 'm5 12 4 4L19 6',
  logout: 'M9 4H4v16h5m6-13 5 5-5 5m5-5H9',
  search: 'M10 3a7 7 0 1 0 0 14 7 7 0 0 0 0-14Zm5 12 6 6',
} as const;

@Component({
  selector: 'app-icon',
  template:
    '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" focusable="false"><path [attr.d]="paths[name()]" /></svg>',
  styles:
    ':host{display:inline-flex;inline-size:1.25rem;block-size:1.25rem;flex-shrink:0;vertical-align:middle}svg{inline-size:100%;block-size:100%}',
})
export class IconComponent {
  readonly name = input<keyof typeof paths>('book');
  protected readonly paths = paths;
}
