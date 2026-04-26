import { Injectable } from '@angular/core';
import { Router, NavigationEnd, ActivatedRoute } from '@angular/router';
import { filter } from 'rxjs/operators';
import { BreadcrumbService } from './breadcrumb.service';

@Injectable({
  providedIn: 'root'
})
export class BreadcrumbResolverService {
  constructor(
    private router: Router,
    private breadcrumbService: BreadcrumbService
  ) {
    this.initializeBreadcrumbs();
  }

  private initializeBreadcrumbs(): void {
    this.router.events
      .pipe(
        filter(event => event instanceof NavigationEnd)
      )
      .subscribe(() => {
        const route = this.findRoute(this.router.routerState.root);
        if (route?.data && (route.data as any)['breadcrumbs']) {
          this.breadcrumbService.setBreadcrumbs((route.data as any)['breadcrumbs']);
        } else {
          this.breadcrumbService.reset();
        }
      });
  }

  private findRoute(route: ActivatedRoute): ActivatedRoute | null {
    if (route.firstChild) {
      return this.findRoute(route.firstChild);
    }
    return route;
  }
}
