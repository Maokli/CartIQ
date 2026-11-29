import { Component, signal } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { Navbar } from '@presentation/shared/components/navbar/navbar';
import { HlmToasterImports } from '@spartan-ng/helm/sonner';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, Navbar, HlmToasterImports],
  templateUrl: './app.html',
})
export class App {
  protected readonly title = signal('CartIQ.WebClient');
}
