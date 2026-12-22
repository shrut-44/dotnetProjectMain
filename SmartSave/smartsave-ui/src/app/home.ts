import { Component, inject, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Api } from './api';

@Component({ imports: [FormsModule, DatePipe, DecimalPipe], template: `
@if (account(); as a) {
  <section class="card">{{ a.holderName }}, account {{ a.accountNumber }}<div class="big">₹{{ a.balance | number:'1.2-2' }}</div>Available balance</section>
  <form class="panel grid" (submit)="$event.preventDefault()">
    <select name="kind" [(ngModel)]="kind" aria-label="Action"><option value="deposit">Deposit</option><option value="withdraw">Withdraw</option><option value="transfer">Transfer</option></select>
    @if (kind === 'transfer') { <input name="to" [(ngModel)]="to" placeholder="To account number" aria-label="To account number"> }
    <input name="amount" type="number" min="1" [(ngModel)]="amount" placeholder="Amount in ₹" aria-label="Amount">
    <input name="note" [(ngModel)]="note" placeholder="Note (optional)" aria-label="Note">
    <button (click)="move()" [disabled]="api.busy() || !amount">Confirm {{ kind }}</button>
  </form>
  <h2>Passbook</h2>
  <div class="scroll"><table><tr><th>Date</th><th>Details</th><th>Amount</th><th>Balance</th></tr>
    @for (t of history(); track t.id) {
      <tr><td>{{ t.createdAt | date:'d MMM' }}</td><td>{{ t.note || t.type }}</td><td [class]="t.amount > 0 ? 'in' : 'out'">{{ t.amount | number:'1.2-2' }}</td><td>{{ t.balanceAfter | number:'1.2-2' }}</td></tr>
    } @empty { <tr><td colspan="4">No transactions yet. Make your first deposit.</td></tr> }
  </table></div>
} @else if (loaded()) {
  <div class="panel"><h2>Open your savings account</h2><p>It starts at ₹0.</p><button (click)="open()">Open account</button></div>
}` })
export class Home {
  api = inject(Api);
  account = signal<any>(null); history = signal<any[]>([]); loaded = signal(false);
  kind = 'deposit'; amount: number | null = null; to = ''; note = '';
  constructor() { this.load(); }
  async load() {
    try { this.account.set(await this.api.get('accounts/my')); this.history.set(await this.api.get('transactions/my')); }
    catch (e: any) { if (e.status !== 404) this.api.say('Couldn’t load your account. Refresh to try again.'); }
    this.loaded.set(true);
  }
  open() { this.api.run(async () => { await this.api.post('accounts/open'); await this.load(); }, 'Account opened'); }
  move() {
    this.api.run(async () => {
      await this.api.post('transactions/' + this.kind, { amount: this.amount, note: this.note || null, toAccountNumber: this.to.trim() });
      this.amount = null; this.note = ''; await this.load();
    }, 'Done. Your passbook is updated.');
  }
}
