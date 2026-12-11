import { Component, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { SolarApiService } from '../../core/services/solar-api.service';
import { AiSourceCitationDto } from '../../core/models/greengrid.models';

interface ChatItem {
  sender: 'User' | 'Assistant';
  text: string;
  sources?: AiSourceCitationDto[];
}

@Component({
  selector: 'app-chat-assistant',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="chat-launcher">
      <button class="chat-fab btn-primary" (click)="isOpen.set(!isOpen())" title="Ask GreenGrid Solar AI">
        <span *ngIf="!isOpen()">☀ AI Solar Assistant</span>
        <span *ngIf="isOpen()">✕ Close</span>
      </button>

      <div class="chat-panel glass-card animate-in" *ngIf="isOpen()">
        <div class="chat-header glass-dark">
          <div>
            <strong>GreenGrid AI Solar Assistant</strong>
            <small>RAG-powered • Grounded in verified solar docs</small>
          </div>
          <button class="close-x" (click)="isOpen.set(false)">✕</button>
        </div>

        <div class="chat-prompts">
          <button class="chip" (click)="askPreset('Am I eligible for the 18% Green Rebate?')">18% Rebate Rules</button>
          <button class="chip" (click)="askPreset('Which solar panels are best for my roof?')">Panel Types</button>
          <button class="chip" (click)="askPreset('What is my current application status?')">My Status</button>
        </div>

        <div class="chat-messages">
          <div *ngFor="let msg of messages()" class="msg-row" [class.user]="msg.sender === 'User'">
            <div class="msg-bubble">
              <p>{{ msg.text }}</p>
              <div class="sources" *ngIf="msg.sources?.length">
                <span class="src-label">Verified Sources:</span>
                <span *ngFor="let s of msg.sources" class="src-pill">{{ s.documentTitle }}</span>
              </div>
            </div>
          </div>
          <div *ngIf="thinking()" class="msg-row">
            <div class="msg-bubble">Searching GreenGrid knowledge base...</div>
          </div>
        </div>

        <form class="chat-input" (ngSubmit)="send()">
          <input
            type="text"
            class="form-control"
            [(ngModel)]="draft"
            name="draft"
            placeholder="Ask about subsidies, panels, inspections..."
            [disabled]="thinking()" />
          <button class="btn btn-primary btn-sm" type="submit" [disabled]="thinking() || !draft.trim()">Send</button>
        </form>
      </div>
    </div>
  `,
  styles: [`
    .chat-launcher { position: fixed; bottom: 22px; right: 22px; z-index: 2200; }
    .chat-fab {
      border-radius: 999px;
      padding: 0.78rem 1.25rem;
      border: none;
      font-weight: 700;
      cursor: pointer;
      box-shadow: 0 12px 28px rgba(6, 40, 28, 0.28);
    }
    .chat-panel {
      position: absolute;
      bottom: 58px;
      right: 0;
      width: 375px;
      max-width: calc(100vw - 32px);
      height: 500px;
      padding: 0;
      display: flex;
      flex-direction: column;
      overflow: hidden;
      background: rgba(255, 255, 255, 0.96);
      box-shadow: 0 18px 46px rgba(6, 40, 28, 0.25);
    }
    .chat-header {
      padding: 0.85rem 1rem;
      border-radius: 0;
      display: flex;
      justify-content: space-between;
      align-items: center;
    }
    .chat-header strong { display: block; font-size: 0.92rem; }
    .chat-header small { font-size: 0.72rem; color: rgba(255,255,255,0.75); }
    .close-x { background: none; border: none; color: #fff; cursor: pointer; font-size: 1rem; }
    .chat-prompts {
      display: flex;
      gap: 0.4rem;
      flex-wrap: wrap;
      padding: 0.55rem 0.75rem;
      border-bottom: 1px solid rgba(20, 83, 45, 0.08);
    }
    .chip {
      border: 1px solid rgba(5, 150, 105, 0.25);
      background: rgba(16, 185, 129, 0.08);
      color: var(--gg-forest-800);
      border-radius: 999px;
      padding: 0.22rem 0.6rem;
      font-size: 0.72rem;
      font-weight: 600;
      cursor: pointer;
    }
    .chat-messages {
      flex: 1;
      overflow-y: auto;
      padding: 0.85rem;
      display: flex;
      flex-direction: column;
      gap: 0.65rem;
    }
    .msg-row { display: flex; }
    .msg-row.user { justify-content: flex-end; }
    .msg-bubble {
      max-width: 86%;
      padding: 0.65rem 0.85rem;
      border-radius: 14px;
      background: #f1f5f3;
      font-size: 0.82rem;
      line-height: 1.45;
      white-space: pre-line;
    }
    .msg-row.user .msg-bubble {
      background: linear-gradient(135deg, var(--gg-forest-700), var(--gg-emerald-600));
      color: #fff;
    }
    .msg-bubble p { margin: 0; }
    .sources { margin-top: 0.45rem; display: flex; flex-wrap: wrap; gap: 0.25rem; align-items: center; }
    .src-label { font-size: 0.68rem; font-weight: 700; color: var(--gg-text-muted); }
    .src-pill {
      font-size: 0.66rem;
      background: #d1fae5;
      color: #065f46;
      padding: 0.1rem 0.4rem;
      border-radius: 6px;
      font-weight: 600;
    }
    .chat-input {
      display: flex;
      gap: 0.5rem;
      padding: 0.7rem;
      border-top: 1px solid rgba(20, 83, 45, 0.1);
    }
  `]
})
export class ChatAssistantComponent {
  private readonly api = inject(SolarApiService);

  readonly isOpen = signal(false);
  readonly thinking = signal(false);
  readonly messages = signal<ChatItem[]>([
    {
      sender: 'Assistant',
      text: 'Hello! I am the GreenGrid Solar Assistant. Ask me about the 18% Green Rebate, panel types, roof suitability, or your application status.'
    }
  ]);

  draft = '';
  private sessionKey?: string;

  askPreset(q: string): void {
    this.draft = q;
    this.send();
  }

  send(): void {
    const text = this.draft.trim();
    if (!text || this.thinking()) return;

    this.messages.update(list => [...list, { sender: 'User', text }]);
    this.draft = '';
    this.thinking.set(true);

    this.api.askAiAssistant(text, this.sessionKey).subscribe({
      next: res => {
        this.sessionKey = res.sessionKey;
        this.messages.update(list => [
          ...list,
          { sender: 'Assistant', text: res.answer, sources: res.sources }
        ]);
        this.thinking.set(false);
      },
      error: () => {
        this.messages.update(list => [
          ...list,
          { sender: 'Assistant', text: 'Unable to reach the GreenGrid AI service right now. Please try again.' }
        ]);
        this.thinking.set(false);
      }
    });
  }
}
