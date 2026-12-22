import { Component, inject, signal } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { Api } from './api';

@Component({ imports: [DecimalPipe], template: `
<h1>Loan requests</h1>
<div class="scroll"><table><tr><th>Customer</th><th>Purpose</th><th>Amount</th><th>Months</th><th></th></tr>
  @for (l of loans(); track l.id) {
    <tr><td>{{ l.customerName }}</td><td>{{ l.purpose }}</td><td>₹{{ l.amount | number }}</td><td>{{ l.months }}</td>
    <td><button (click)="decide(l.id, 'approve')" [disabled]="api.busy()">Approve</button><button class="alt" (click)="decide(l.id, 'reject')">Reject</button></td></tr>
  } @empty { <tr><td colspan="5">Nothing waiting for approval.</td></tr> }
</table></div>
<h2 style="margin-top:2rem">Accounts</h2>
<div class="scroll"><table><tr><th>Holder</th><th>Number</th><th>Balance</th></tr>
  @for (a of accounts(); track a.id) { <tr><td>{{ a.holderName }}</td><td>{{ a.accountNumber }}</td><td>₹{{ a.balance | number:'1.2-2' }}</td></tr> }
</table></div>` })
export class Admin {
  api = inject(Api); loans = signal<any[]>([]); accounts = signal<any[]>([]);
  constructor() { this.api.run(() => this.load()); }
  async load() { this.loans.set(await this.api.get('loans?status=Pending')); this.accounts.set(await this.api.get('accounts?pageSize=100')); }
  decide(id: number, what: string) { this.api.run(async () => { await this.api.post(`loans/${id}/${what}`); await this.load(); }, what === 'approve' ? 'Loan approved' : 'Loan rejected'); }
}
