import { Component, inject, signal } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Api } from './api';

@Component({ imports: [FormsModule, DecimalPipe], template: `
<h1>Loans</h1>
<div class="panel grid">
  <input type="number" [(ngModel)]="amount" placeholder="Amount, ₹1,000 to ₹5,00,000" aria-label="Amount">
  <input type="number" [(ngModel)]="months" placeholder="Months, 3 to 60" aria-label="Months">
  <input [(ngModel)]="purpose" placeholder="Purpose" aria-label="Purpose">
  <button (click)="apply()">Apply for loan</button>
</div>
<div class="scroll"><table><tr><th>Purpose</th><th>Amount</th><th>Monthly</th><th>Status</th><th></th></tr>
  @for (l of loans(); track l.id) {
    <tr><td>{{ l.purpose }}</td><td>₹{{ l.amount | number }}</td><td>₹{{ l.emi | number:'1.2-2' }} × {{ l.months }}</td><td>{{ l.status }}</td>
    <td>@if (l.status === 'Approved') { <button (click)="payOff(l.id)" [disabled]="api.busy()">Pay off early</button> }</td></tr>
  } @empty { <tr><td colspan="5">No loans yet.</td></tr> }
</table></div>` })
export class Loans {
  api = inject(Api); loans = signal<any[]>([]);
  amount: number | null = null; months: number | null = null; purpose = '';
  constructor() { this.api.run(() => this.load()); }
  async load() { this.loans.set(await this.api.get('loans/my')); }
  apply() { this.api.run(async () => { await this.api.post('loans', { amount: this.amount, months: this.months, purpose: this.purpose }); await this.load(); }, 'Application sent'); }
  payOff(id: number) {
    if (!confirm('Pay off this loan now? Future interest is not charged.')) return;
    this.api.run(async () => { const r = await this.api.post(`loans/${id}/payoff`); await this.load(); setTimeout(() => this.api.say(`Loan paid off. ₹${r.paid} debited.`)); });
  }
}
