import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule, ActivatedRoute } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { InputTextModule } from 'primeng/inputtext';
import { CardModule } from 'primeng/card';
import { ButtonModule } from 'primeng/button';
import { HelpService, HelpTopic } from '../../shared/services/help.service';

@Component({
  selector: 'app-help',
  standalone: true,
  imports: [CommonModule, RouterModule, FormsModule, InputTextModule, CardModule, ButtonModule],
  templateUrl: './help.component.html',
  styleUrls: ['./help.component.scss']
})
export class HelpComponent implements OnInit {
  allTopics: HelpTopic[] = [];
  filteredTopics: HelpTopic[] = [];
  categories: string[] = [];
  selectedCategory: string = '';
  searchTerm: string = '';
  selectedTopic: HelpTopic | null = null;

  constructor(
    private helpService: HelpService,
    private route: ActivatedRoute
  ) {}

  ngOnInit(): void {
    this.allTopics = this.helpService.getTopics();
    this.categories = this.helpService.getCategories();
    this.filteredTopics = this.allTopics;

    // Check if topic ID is in route
    this.route.queryParams.subscribe(params => {
      if (params['topic']) {
        this.selectedTopic = this.helpService.getTopicById(params['topic']) || null;
      }
    });
  }

  filterByCategory(category: string): void {
    this.selectedCategory = category;
    if (category) {
      this.filteredTopics = this.helpService.getTopicsByCategory(category);
    } else {
      this.filteredTopics = this.allTopics;
    }
  }

  onSearch(): void {
    if (this.searchTerm.trim()) {
      this.filteredTopics = this.helpService.searchTopics(this.searchTerm);
      this.selectedCategory = '';
    } else {
      this.filteredTopics = this.allTopics;
    }
  }

  selectTopic(topic: HelpTopic): void {
    this.selectedTopic = topic;
  }

  closeTopic(): void {
    this.selectedTopic = null;
  }
}
