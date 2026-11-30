import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-footer',
  standalone: true,
  imports: [RouterLink],
  template: `
    <footer class="site-footer">
      <div class="container footer-grid">
        <div>
          <div class="footer-brand">MedCare <strong>Pharmacy</strong></div>
          <p class="muted">
            Licensed-workflow pharmacy ordering platform with pharmacist prescription verification and batch expiry tracking.
          </p>
        </div>

        <div>
          <h4>Quick Links</h4>
          <ul>
            <li><a routerLink="/medicines">Medicine Catalogue</a></li>
            <li><a routerLink="/categories">Categories</a></li>
            <li><a routerLink="/prescriptions">Prescription Upload</a></li>
            <li><a routerLink="/orders">Track Orders</a></li>
          </ul>
        </div>

        <div>
          <h4>Policies &amp; Contact</h4>
          <p class="muted">Prescription medicines are dispensed only after verification by an authorized pharmacist.</p>
          <p class="muted">Support: support&#64;medcare-pharmacy.local | +1 (800) 555-0199</p>
        </div>
      </div>
      <div class="container footer-bottom">
        <span>© 2026 MedCare Pharmacy. Informational catalog only; not a substitute for professional medical advice.</span>
      </div>
    </footer>
  `,
  styles: [`
    .site-footer {
      margin-top: 56px;
      background: #ffffff;
      border-top: 1px solid var(--line);
      padding: 36px 0 20px;
      font-size: 14px;
    }
    .footer-grid {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(230px, 1fr));
      gap: 24px;
    }
    .footer-brand { font-size: 18px; font-weight: 700; margin-bottom: 8px; }
    .footer-brand strong { color: var(--brand); }
    ul { list-style: none; padding: 0; margin: 0; }
    li { margin-bottom: 6px; }
    h4 { font-size: 14px; margin-bottom: 10px; }
    .footer-bottom {
      margin-top: 24px;
      padding-top: 16px;
      border-top: 1px solid var(--line);
      font-size: 12px;
      color: var(--muted);
    }
  `],
})
export class FooterComponent {}
