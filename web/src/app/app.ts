import { Component, effect, inject } from '@angular/core';
import { RouterLink, RouterOutlet } from '@angular/router';

import { AuthService } from './services/auth.service';
import { RealtimeService } from './services/realtime.service';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink],
  templateUrl: './app.html',
  styleUrl: './app.css',
})
export class App {
  auth = inject(AuthService);
  realtime = inject(RealtimeService);

  constructor() {
    // Автоматически подключаемся к хабу при входе и отключаемся при выходе
    effect(() => {
      if (this.auth.isLoggedIn()) {
        this.realtime.start();
      } else {
        this.realtime.stop();
      }
    });
  }
}
