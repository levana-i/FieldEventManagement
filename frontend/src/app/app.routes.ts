import { Routes } from '@angular/router';
import { roleGuard } from './role.guard';
import { Login } from './pages/login';
import { Dispatcher } from './pages/dispatcher';
import { Technician } from './pages/technician';
import { EventDetails } from './pages/event-details';

export const routes: Routes = [
  { path: 'login', component: Login },
  { path: 'dispatcher', component: Dispatcher, canActivate: [roleGuard('Dispatcher')] },
  { path: 'technician', component: Technician, canActivate: [roleGuard('Technician')] },
  { path: 'events/:id', component: EventDetails, canActivate: [roleGuard()] },
  { path: '**', redirectTo: 'login' },
];
