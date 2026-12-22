import { Component, inject, signal } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Api } from './api';

@Component({ imports: [FormsModule, DecimalPipe], template: `
<h1>Saving goals</h1>
<button (click)="act('goals/auto-save', 'Auto-save finished')">Run auto-save</button>
<div class="grid">
  @for (g of goals(); track g.id) {
    <div class="panel"><h2>{{ g.icon }} {{ g.name }}</h2>
      <progress [value]="g.savedAmount" [max]="g.targetAmount"></progress>
      <p>₹{{ g.savedAmount | number }} of ₹{{ g.targetAmount | number }}</p>
      @if (g.savedAmount < g.targetAmount) {
        <input #amt type="number" min="1" placeholder="Amount" aria-label="Amount to add">
        <button (click)="act('goals/' + g.id + '/add', 'Money added', { amount: +amt.value })">Add money</button>
      }
      <button class="alt" (click)="close(g.id)">Close goal</button></div>
  }
  <div class="panel"><h2>New goal</h2>
    <input [(ngModel)]="name" placeholder="What are you saving for?" aria-label="Goal name">
    <input type="number" [(ngModel)]="target" placeholder="Target ₹" aria-label="Target">
    <input type="number" [(ngModel)]="auto" placeholder="Auto-save ₹ (optional)" aria-label="Auto-save amount">
    <button (click)="act('goals', 'Goal created', { name, targetAmount: target, autoSaveAmount: auto || 0 })">Create goal</button></div>
</div>` })
export class Goals {
  api = inject(Api); goals = signal<any[]>([]);
  name = ''; target: number | null = null; auto: number | null = null;
  constructor() { this.api.run(() => this.load()); }
  async load() { this.goals.set(await this.api.get('goals/my')); }
  act(url: string, done: string, body?: unknown) { this.api.run(async () => { await this.api.post(url, body); await this.load(); }, done); }
  close(id: number) { if (confirm('Close this goal and return the money to your account?')) this.api.run(async () => { await this.api.del('goals/' + id); await this.load(); }, 'Goal closed'); }
}
