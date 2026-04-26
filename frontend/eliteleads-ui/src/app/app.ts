import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { BreadcrumbResolverService } from './shared/services/breadcrumb-resolver.service';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet],
  templateUrl: './app.html',
  styleUrl: './app.scss',
  providers: [BreadcrumbResolverService]
})
export class App {
  title = 'EliteLeads';
}
