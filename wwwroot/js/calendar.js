// Calendar System - Professional NIST Compliance Calendar
// Supports Month, Week, Day, and Agenda views

class ComplianceCalendar {
    constructor() {
        this.currentDate = new Date();
        this.viewType = 'month';
        this.events = [];
        this.selectedEventId = null;
        this.filters = {
            category: '',
            status: '',
            priority: ''
        };

        // Category colors
        this.categoryColors = {
            'POA&M': '#3b82f6',
            'STP': '#8b5cf6',
            'Document': '#10b981',
            'Training': '#f59e0b',
            'Assessment': '#ef4444',
            'Meeting': '#06b6d4',
            'Deadline': '#ec4899',
            'Custom': '#6b7280'
        };

        this.init();
    }

    init() {
        this.bindEvents();
        this.loadEvents();
    }

    bindEvents() {
        // View type toggles
        document.querySelectorAll('input[name="viewType"]').forEach(radio => {
            radio.addEventListener('change', (e) => {
                this.viewType = e.target.value;
                this.switchView();
            });
        });

        // Navigation buttons
        document.getElementById('prevBtn').addEventListener('click', () => this.navigate(-1));
        document.getElementById('nextBtn').addEventListener('click', () => this.navigate(1));
        document.getElementById('todayBtn').addEventListener('click', () => this.goToToday());

        // Filter controls
        document.getElementById('categoryFilter').addEventListener('change', (e) => {
            this.filters.category = e.target.value;
            this.loadEvents();
        });

        document.getElementById('statusFilter').addEventListener('change', (e) => {
            this.filters.status = e.target.value;
            this.loadEvents();
        });

        document.getElementById('priorityFilter').addEventListener('change', (e) => {
            this.filters.priority = e.target.value;
            this.loadEvents();
        });

        document.getElementById('clearFiltersBtn').addEventListener('click', () => this.clearFilters());

        // Add event button
        document.getElementById('addEventBtn').addEventListener('click', () => this.showEventForm());

        // Event form
        document.getElementById('eventForm').addEventListener('submit', (e) => this.handleEventSubmit(e));

        // Event modal actions
        const editBtn = document.getElementById('editEventBtn');
        const completeBtn = document.getElementById('completeEventBtn');
        const deleteBtn = document.getElementById('deleteEventBtn');

        if (editBtn) editBtn.addEventListener('click', () => this.editEvent());
        if (completeBtn) completeBtn.addEventListener('click', () => this.completeEvent());
        if (deleteBtn) deleteBtn.addEventListener('click', () => this.deleteEvent());

        // All day checkbox
        document.getElementById('eventIsAllDay').addEventListener('change', (e) => {
            const timeFields = document.querySelectorAll('#eventStartTime, #eventEndTime');
            timeFields.forEach(field => {
                field.disabled = e.target.checked;
                if (e.target.checked) field.value = '';
            });
        });

        // Recurring checkbox
        document.getElementById('eventIsRecurring').addEventListener('change', (e) => {
            const recurrenceFields = document.querySelectorAll('#recurrenceFields, #recurrenceIntervalFields, #recurrenceEndFields');
            recurrenceFields.forEach(field => {
                field.style.display = e.target.checked ? 'block' : 'none';
            });
        });
    }

    async loadEvents() {
        try {
            document.getElementById('calendarLoading').style.display = 'block';

            const start = this.getViewStartDate();
            const end = this.getViewEndDate();

            const params = new URLSearchParams({
                start: start.toISOString(),
                end: end.toISOString(),
                category: this.filters.category,
                status: this.filters.status,
                priority: this.filters.priority
            });

            const response = await fetch(`/Calendar/GetEvents?${params}`);
            const result = await response.json();

            if (result.success) {
                this.events = result.events;
                this.renderCalendar();
                this.loadUpcomingEvents(); // Also load upcoming events table
                this.loadOverdueEvents(); // Also load overdue events table
            } else {
                this.showError(result.message || 'Failed to load events');
            }
        } catch (error) {
            console.error('Error loading events:', error);
            this.showError('An error occurred while loading events');
        } finally {
            document.getElementById('calendarLoading').style.display = 'none';
        }
    }

    getViewStartDate() {
        const date = new Date(this.currentDate);

        switch (this.viewType) {
            case 'month':
                // Start from first day of month, but include previous month days to fill week
                date.setDate(1);
                const firstDay = date.getDay();
                date.setDate(date.getDate() - firstDay);
                return date;

            case 'week':
                // Start from Sunday of current week
                const day = date.getDay();
                date.setDate(date.getDate() - day);
                return date;

            case 'day':
                date.setHours(0, 0, 0, 0);
                return date;

            case 'agenda':
                // Start from today
                date.setHours(0, 0, 0, 0);
                return date;

            default:
                return date;
        }
    }

    getViewEndDate() {
        const date = new Date(this.currentDate);

        switch (this.viewType) {
            case 'month':
                // End at last day of month, but include next month days to fill week
                date.setMonth(date.getMonth() + 1, 0);
                const lastDay = date.getDay();
                date.setDate(date.getDate() + (6 - lastDay));
                return date;

            case 'week':
                // End at Saturday of current week
                const day = date.getDay();
                date.setDate(date.getDate() + (6 - day));
                return date;

            case 'day':
                date.setHours(23, 59, 59, 999);
                return date;

            case 'agenda':
                // End 3 months from now
                date.setMonth(date.getMonth() + 3);
                return date;

            default:
                return date;
        }
    }

    renderCalendar() {
        this.updateTitle();

        switch (this.viewType) {
            case 'month':
                this.renderMonthView();
                break;
            case 'week':
                this.renderWeekView();
                break;
            case 'day':
                this.renderDayView();
                break;
            case 'agenda':
                this.renderAgendaView();
                break;
        }
    }

    renderMonthView() {
        const container = document.querySelector('#monthViewContainer .calendar-grid');
        container.innerHTML = '';

        // Create month grid
        const grid = document.createElement('div');
        grid.className = 'month-calendar';

        // Day headers
        const dayHeaders = ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'];
        const headerRow = document.createElement('div');
        headerRow.className = 'calendar-header-row';

        dayHeaders.forEach(day => {
            const cell = document.createElement('div');
            cell.className = 'calendar-header-cell';
            cell.textContent = day;
            headerRow.appendChild(cell);
        });
        grid.appendChild(headerRow);

        // Calculate calendar days
        const startDate = this.getViewStartDate();
        const endDate = this.getViewEndDate();
        const currentMonthStart = new Date(this.currentDate.getFullYear(), this.currentDate.getMonth(), 1);
        const currentMonth = currentMonthStart.getMonth();

        let currentDay = new Date(startDate);
        let weekRow = null;

        while (currentDay <= endDate) {
            if (currentDay.getDay() === 0) {
                weekRow = document.createElement('div');
                weekRow.className = 'calendar-week-row';
                grid.appendChild(weekRow);
            }

            const dayCell = document.createElement('div');
            dayCell.className = 'calendar-day-cell';

            // Mark if day is in current month
            if (currentDay.getMonth() !== currentMonth) {
                dayCell.classList.add('other-month');
            }

            // Mark if day is today
            if (this.isToday(currentDay)) {
                dayCell.classList.add('today');
            }

            // Day number
            const dayNumber = document.createElement('div');
            dayNumber.className = 'day-number';
            dayNumber.textContent = currentDay.getDate();
            dayCell.appendChild(dayNumber);

            // Events for this day
            const dayEvents = this.getEventsForDate(currentDay);
            const eventsContainer = document.createElement('div');
            eventsContainer.className = 'day-events';

            dayEvents.slice(0, 3).forEach(event => {
                const eventItem = this.createMonthEventItem(event);
                eventsContainer.appendChild(eventItem);
            });

            if (dayEvents.length > 3) {
                const moreText = document.createElement('div');
                moreText.className = 'more-events';
                moreText.textContent = `+${dayEvents.length - 3} more`;
                moreText.addEventListener('click', () => this.showDayEvents(currentDay, dayEvents));
                eventsContainer.appendChild(moreText);
            }

            dayCell.appendChild(eventsContainer);
            weekRow.appendChild(dayCell);

            currentDay.setDate(currentDay.getDate() + 1);
        }

        container.appendChild(grid);
    }

    renderWeekView() {
        const container = document.querySelector('#weekViewContainer .week-grid');
        container.innerHTML = '';

        const weekStart = this.getViewStartDate();
        const weekEnd = this.getViewEndDate();

        // Create week grid
        const grid = document.createElement('div');
        grid.className = 'week-calendar';

        // Time column header
        const timeHeader = document.createElement('div');
        timeHeader.className = 'week-time-header';
        timeHeader.textContent = 'Time';
        grid.appendChild(timeHeader);

        // Day headers
        const currentDay = new Date(weekStart);
        for (let i = 0; i < 7; i++) {
            const dayHeader = document.createElement('div');
            dayHeader.className = 'week-day-header';
            if (this.isToday(currentDay)) {
                dayHeader.classList.add('today');
            }
            dayHeader.innerHTML = `
                <div class="week-day-name">${currentDay.toLocaleDateString('en-US', { weekday: 'short' })}</div>
                <div class="week-day-number">${currentDay.getDate()}</div>
            `;
            grid.appendChild(dayHeader);
            currentDay.setDate(currentDay.getDate() + 1);
        }

        // Time slots (24 hours)
        for (let hour = 0; hour < 24; hour++) {
            // Time label
            const timeLabel = document.createElement('div');
            timeLabel.className = 'week-time-label';
            timeLabel.textContent = `${hour.toString().padStart(2, '0')}:00`;
            grid.appendChild(timeLabel);

            // Day cells for this hour
            const dayStart = new Date(weekStart);
            for (let day = 0; day < 7; day++) {
                const cell = document.createElement('div');
                cell.className = 'week-time-cell';
                cell.dataset.date = dayStart.toISOString().split('T')[0];
                cell.dataset.hour = hour;

                // Find events for this time slot
                const cellEvents = this.getEventsForTimeSlot(dayStart, hour);
                cellEvents.forEach(event => {
                    const eventItem = this.createWeekEventItem(event);
                    cell.appendChild(eventItem);
                });

                grid.appendChild(cell);
                dayStart.setDate(dayStart.getDate() + 1);
            }
        }

        container.appendChild(grid);
    }

    renderDayView() {
        const container = document.querySelector('#dayViewContainer .day-grid');
        container.innerHTML = '';

        // Create day view
        const dayView = document.createElement('div');
        dayView.className = 'day-calendar';

        // Header
        const header = document.createElement('div');
        header.className = 'day-header';
        header.innerHTML = `
            <h4>${this.currentDate.toLocaleDateString('en-US', { weekday: 'long', year: 'numeric', month: 'long', day: 'numeric' })}</h4>
        `;
        dayView.appendChild(header);

        // Time slots
        const dayEvents = this.getEventsForDate(this.currentDate);

        for (let hour = 0; hour < 24; hour++) {
            const timeSlot = document.createElement('div');
            timeSlot.className = 'day-time-slot';

            const timeLabel = document.createElement('div');
            timeLabel.className = 'day-time-label';
            timeLabel.textContent = `${hour.toString().padStart(2, '0')}:00`;

            const eventsContainer = document.createElement('div');
            eventsContainer.className = 'day-events-container';

            // Find events for this hour
            const hourEvents = dayEvents.filter(event => {
                const eventDate = new Date(event.start);
                return eventDate.getHours() === hour;
            });

            hourEvents.forEach(event => {
                const eventItem = this.createDayEventItem(event);
                eventsContainer.appendChild(eventItem);
            });

            timeSlot.appendChild(timeLabel);
            timeSlot.appendChild(eventsContainer);
            dayView.appendChild(timeSlot);
        }

        container.appendChild(dayView);
    }

    renderAgendaView() {
        const container = document.querySelector('#agendaViewContainer .agenda-list');
        container.innerHTML = '';

        if (this.events.length === 0) {
            container.innerHTML = '<div class="text-center text-muted-foreground py-5">No upcoming events</div>';
            return;
        }

        // Group events by date
        const eventsByDate = {};
        this.events.forEach(event => {
            const date = new Date(event.start).toDateString();
            if (!eventsByDate[date]) {
                eventsByDate[date] = [];
            }
            eventsByDate[date].push(event);
        });

        // Render grouped events
        Object.keys(eventsByDate).sort((a, b) => new Date(a) - new Date(b)).forEach(dateStr => {
            const date = new Date(dateStr);
            const dayEvents = eventsByDate[dateStr];

            const daySection = document.createElement('div');
            daySection.className = 'agenda-day-section';

            const dayHeader = document.createElement('div');
            dayHeader.className = 'agenda-day-header';
            dayHeader.innerHTML = `
                <h5 class="mb-0">${date.toLocaleDateString('en-US', { weekday: 'long', year: 'numeric', month: 'long', day: 'numeric' })}</h5>
                <span class="badge bg-secondary">${dayEvents.length} event${dayEvents.length !== 1 ? 's' : ''}</span>
            `;
            daySection.appendChild(dayHeader);

            const eventsList = document.createElement('div');
            eventsList.className = 'agenda-events-list';

            dayEvents.forEach(event => {
                const eventItem = this.createAgendaEventItem(event);
                eventsList.appendChild(eventItem);
            });

            daySection.appendChild(eventsList);
            container.appendChild(daySection);
        });
    }

    createMonthEventItem(event) {
        const item = document.createElement('div');
        item.className = 'month-event-item';
        item.style.borderLeftColor = event.color || this.categoryColors[event.eventCategory] || '#6b7280';
        item.textContent = event.title;
        item.title = event.title;

        if (event.isOverdue) {
            item.classList.add('overdue');
        }

        item.addEventListener('click', (e) => {
            e.stopPropagation();
            this.showEventDetails(event.id);
        });

        return item;
    }

    createWeekEventItem(event) {
        const item = document.createElement('div');
        item.className = 'week-event-item';
        item.style.backgroundColor = event.color || this.categoryColors[event.eventCategory] || '#6b7280';
        item.textContent = event.title;
        item.title = event.title;

        item.addEventListener('click', () => this.showEventDetails(event.id));

        return item;
    }

    createDayEventItem(event) {
        const item = document.createElement('div');
        item.className = 'day-event-item';
        item.style.borderLeftColor = event.color || this.categoryColors[event.eventCategory] || '#6b7280';

        const startTime = new Date(event.start).toLocaleTimeString('en-US', { hour: '2-digit', minute: '2-digit' });
        const endTime = event.end ? new Date(event.end).toLocaleTimeString('en-US', { hour: '2-digit', minute: '2-digit' }) : '';

        item.innerHTML = `
            <div class="event-time">${startTime}${endTime ? ' - ' + endTime : ''}</div>
            <div class="event-title">${this.escapeHtml(event.title)}</div>
            <div class="event-category">${this.escapeHtml(event.eventCategory)}</div>
        `;

        item.addEventListener('click', () => this.showEventDetails(event.id));

        return item;
    }

    createAgendaEventItem(event) {
        const item = document.createElement('div');
        item.className = 'agenda-event-item';

        const startTime = event.isAllDay ? 'All Day' : new Date(event.start).toLocaleTimeString('en-US', { hour: '2-digit', minute: '2-digit' });

        item.innerHTML = `
            <div class="agenda-event-indicator" style="background-color: ${event.color || this.categoryColors[event.eventCategory] || '#6b7280'}"></div>
            <div class="agenda-event-content">
                <div class="d-flex justify-content-between align-items-start mb-2">
                    <h6 class="mb-0">${this.escapeHtml(event.title)}</h6>
                    <span class="badge bg-${event.statusVariant}">${this.escapeHtml(event.status)}</span>
                </div>
                <div class="text-muted-foreground small">
                    <span class="me-3"><i class="bi bi-clock"></i> ${startTime}</span>
                    <span class="me-3"><i class="bi bi-tag"></i> ${this.escapeHtml(event.eventCategory)}</span>
                    <span class="badge bg-${event.priorityVariant}">${this.escapeHtml(event.priority)}</span>
                </div>
                ${event.description ? `<p class="mb-0 mt-2">${this.escapeHtml(event.description)}</p>` : ''}
            </div>
        `;

        item.addEventListener('click', () => this.showEventDetails(event.id));

        return item;
    }

    getEventsForDate(date) {
        const dateStr = date.toISOString().split('T')[0];
        return this.events.filter(event => {
            const eventDateStr = new Date(event.start).toISOString().split('T')[0];
            return eventDateStr === dateStr;
        });
    }

    getEventsForTimeSlot(date, hour) {
        const dateStr = date.toISOString().split('T')[0];
        return this.events.filter(event => {
            const eventDate = new Date(event.start);
            const eventDateStr = eventDate.toISOString().split('T')[0];
            const eventHour = eventDate.getHours();
            return eventDateStr === dateStr && eventHour === hour;
        });
    }

    isToday(date) {
        const today = new Date();
        return date.toDateString() === today.toDateString();
    }

    navigate(direction) {
        switch (this.viewType) {
            case 'month':
                this.currentDate.setMonth(this.currentDate.getMonth() + direction);
                break;
            case 'week':
                this.currentDate.setDate(this.currentDate.getDate() + (7 * direction));
                break;
            case 'day':
                this.currentDate.setDate(this.currentDate.getDate() + direction);
                break;
            case 'agenda':
                this.currentDate.setMonth(this.currentDate.getMonth() + direction);
                break;
        }
        this.loadEvents();
    }

    goToToday() {
        this.currentDate = new Date();
        this.loadEvents();
    }

    switchView() {
        // Hide all views
        document.querySelectorAll('.calendar-view').forEach(view => {
            view.style.display = 'none';
        });

        // Show selected view
        document.getElementById(`${this.viewType}ViewContainer`).style.display = 'block';

        this.loadEvents();
    }

    updateTitle() {
        const titleEl = document.getElementById('calendarTitle');

        switch (this.viewType) {
            case 'month':
                titleEl.textContent = this.currentDate.toLocaleDateString('en-US', { month: 'long', year: 'numeric' });
                break;
            case 'week':
                const weekStart = this.getViewStartDate();
                const weekEnd = this.getViewEndDate();
                titleEl.textContent = `${weekStart.toLocaleDateString('en-US', { month: 'short', day: 'numeric' })} - ${weekEnd.toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' })}`;
                break;
            case 'day':
                titleEl.textContent = this.currentDate.toLocaleDateString('en-US', { weekday: 'long', month: 'long', day: 'numeric', year: 'numeric' });
                break;
            case 'agenda':
                titleEl.textContent = 'Upcoming Events';
                break;
        }
    }

    clearFilters() {
        this.filters = { category: '', status: '', priority: '' };
        document.getElementById('categoryFilter').value = '';
        document.getElementById('statusFilter').value = '';
        document.getElementById('priorityFilter').value = '';
        this.loadEvents();
    }

    async showEventDetails(eventId) {
        try {
            const response = await fetch(`/Calendar/EventDetails?id=${eventId}`);
            const result = await response.json();

            if (result.success) {
                this.selectedEventId = eventId;
                this.renderEventDetails(result.data);
                const modal = new bootstrap.Modal(document.getElementById('eventDetailsModal'));
                modal.show();
            } else {
                this.showError(result.message || 'Failed to load event details');
            }
        } catch (error) {
            console.error('Error loading event details:', error);
            this.showError('An error occurred while loading event details');
        }
    }

    renderEventDetails(event) {
        const content = document.getElementById('eventDetailsContent');

        content.innerHTML = `
            <div class="row g-3">
                <div class="col-12">
                    <h5>${this.escapeHtml(event.Title)}</h5>
                    <div class="mb-3">
                        <span class="badge bg-${event.statusVariant} me-2">${this.escapeHtml(event.Status)}</span>
                        <span class="badge bg-${event.priorityVariant}">${this.escapeHtml(event.Priority)}</span>
                    </div>
                </div>

                ${event.Description ? `
                <div class="col-12">
                    <h6>Description</h6>
                    <p>${this.escapeHtml(event.Description)}</p>
                </div>
                ` : ''}

                <div class="col-md-6">
                    <h6>Date & Time</h6>
                    <p class="mb-1"><strong>Start:</strong> ${event.startDate} ${event.startTime || ''}</p>
                    ${event.endDate ? `<p class="mb-1"><strong>End:</strong> ${event.endDate} ${event.endTime || ''}</p>` : ''}
                    ${event.IsAllDay ? '<span class="badge bg-info">All Day</span>' : ''}
                </div>

                <div class="col-md-6">
                    <h6>Category & Type</h6>
                    <p class="mb-1"><strong>Category:</strong> ${this.escapeHtml(event.EventCategory)}</p>
                    <p class="mb-0"><strong>Type:</strong> ${this.escapeHtml(event.eventType)}</p>
                </div>

                ${event.Location || event.MeetingUrl ? `
                <div class="col-12">
                    <h6>Location</h6>
                    ${event.Location ? `<p class="mb-1"><strong>Location:</strong> ${this.escapeHtml(event.Location)}</p>` : ''}
                    ${event.MeetingUrl ? `<p class="mb-0"><strong>Meeting URL:</strong> <a href="${this.escapeHtml(event.MeetingUrl)}" target="_blank">${this.escapeHtml(event.MeetingUrl)}</a></p>` : ''}
                </div>
                ` : ''}

                ${event.AssignedTo || event.Attendees ? `
                <div class="col-12">
                    <h6>Participants</h6>
                    ${event.AssignedTo ? `<p class="mb-1"><strong>Assigned To:</strong> ${this.escapeHtml(event.AssignedTo)}</p>` : ''}
                    ${event.Attendees ? `<p class="mb-0"><strong>Attendees:</strong> ${this.escapeHtml(event.Attendees)}</p>` : ''}
                </div>
                ` : ''}

                ${event.relatedTitle ? `
                <div class="col-12">
                    <h6>Related Item</h6>
                    <p class="mb-0"><a href="${event.relatedUrl}" target="_blank">${this.escapeHtml(event.relatedTitle)}</a></p>
                </div>
                ` : ''}

                ${event.IsCompleted ? `
                <div class="col-12">
                    <div class="alert alert-success">
                        <strong>Completed:</strong> ${event.completedDate}
                        ${event.CompletionNotes ? `<br><strong>Notes:</strong> ${this.escapeHtml(event.CompletionNotes)}` : ''}
                    </div>
                </div>
                ` : ''}

                ${event.isOverdue ? `
                <div class="col-12">
                    <div class="alert alert-danger">
                        <strong>This event is overdue!</strong>
                    </div>
                </div>
                ` : ''}
            </div>
        `;

        // Show/hide action buttons
        document.getElementById('editEventBtn').style.display = event.IsCompleted ? 'none' : 'inline-block';
        document.getElementById('completeEventBtn').style.display = event.IsCompleted ? 'none' : 'inline-block';
        document.getElementById('deleteEventBtn').style.display = 'inline-block';
    }

    showEventForm(eventData = null) {
        const modal = new bootstrap.Modal(document.getElementById('eventFormModal'));
        const form = document.getElementById('eventForm');
        form.reset();

        if (eventData) {
            // Populate form for editing
            document.getElementById('eventFormModalLabel').textContent = 'Edit Event';
            // Populate form fields...
        } else {
            document.getElementById('eventFormModalLabel').textContent = 'Create Event';
        }

        modal.show();
    }

    async handleEventSubmit(e) {
        e.preventDefault();

        const formData = new FormData(e.target);
        const eventData = Object.fromEntries(formData);

        // Combine date and time fields
        const startDate = eventData.StartDate;
        const startTime = eventData.StartTime || '00:00';
        eventData.StartDate = `${startDate}T${startTime}:00`;

        if (eventData.EndDate) {
            const endTime = eventData.EndTime || '23:59';
            eventData.EndDate = `${eventData.EndDate}T${endTime}:00`;
        }

        try {
            const url = eventData.Id ? '/Calendar/UpdateEvent' : '/Calendar/CreateEvent';
            const response = await fetch(url, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                    'RequestVerificationToken': document.querySelector('input[name="__RequestVerificationToken"]').value
                },
                body: JSON.stringify(eventData)
            });

            const result = await response.json();

            if (result.success) {
                bootstrap.Modal.getInstance(document.getElementById('eventFormModal')).hide();
                this.showSuccess(result.message || 'Event saved successfully');
                this.loadEvents();
            } else {
                this.showError(result.message || 'Failed to save event');
            }
        } catch (error) {
            console.error('Error saving event:', error);
            this.showError('An error occurred while saving the event');
        }
    }

    async completeEvent() {
        if (!this.selectedEventId) return;

        const notes = prompt('Completion notes (optional):');

        try {
            const response = await fetch('/Calendar/CompleteEvent', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                    'RequestVerificationToken': document.querySelector('input[name="__RequestVerificationToken"]').value
                },
                body: JSON.stringify({
                    id: this.selectedEventId,
                    completionNotes: notes
                })
            });

            const result = await response.json();

            if (result.success) {
                bootstrap.Modal.getInstance(document.getElementById('eventDetailsModal')).hide();
                this.showSuccess(result.message || 'Event marked as completed');
                this.loadEvents();
            } else {
                this.showError(result.message || 'Failed to complete event');
            }
        } catch (error) {
            console.error('Error completing event:', error);
            this.showError('An error occurred while completing the event');
        }
    }

    async deleteEvent() {
        if (!this.selectedEventId) return;

        if (!confirm('Are you sure you want to delete this event?')) return;

        try {
            const response = await fetch('/Calendar/DeleteEvent', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                    'RequestVerificationToken': document.querySelector('input[name="__RequestVerificationToken"]').value
                },
                body: JSON.stringify({ id: this.selectedEventId })
            });

            const result = await response.json();

            if (result.success) {
                bootstrap.Modal.getInstance(document.getElementById('eventDetailsModal')).hide();
                this.showSuccess(result.message || 'Event deleted successfully');
                this.loadEvents();
            } else {
                this.showError(result.message || 'Failed to delete event');
            }
        } catch (error) {
            console.error('Error deleting event:', error);
            this.showError('An error occurred while deleting the event');
        }
    }

    editEvent() {
        // Load event data and show form
        const event = this.events.find(e => e.id === this.selectedEventId);
        if (event) {
            bootstrap.Modal.getInstance(document.getElementById('eventDetailsModal')).hide();
            this.showEventForm(event);
        }
    }

    showDayEvents(date, events) {
        // Could implement a modal to show all events for a day
        console.log('Show day events:', date, events);
    }

    escapeHtml(text) {
        if (!text) return '';
        const div = document.createElement('div');
        div.textContent = text;
        return div.innerHTML;
    }

    async loadUpcomingEvents() {
        try {
            const tbody = document.querySelector('#upcomingEventsTable tbody');

            // Get upcoming events (next 30 days)
            const now = new Date();
            const futureDate = new Date();
            futureDate.setDate(futureDate.getDate() + 30);

            const params = new URLSearchParams({
                start: now.toISOString(),
                end: futureDate.toISOString()
            });

            const response = await fetch(`/Calendar/GetEvents?${params}`);
            const result = await response.json();

            if (result.success && result.events) {
                // Sort by date and take first 10
                const upcomingEvents = result.events
                    .filter(e => !e.isCompleted)
                    .sort((a, b) => new Date(a.start) - new Date(b.start))
                    .slice(0, 10);

                if (upcomingEvents.length === 0) {
                    tbody.innerHTML = '<tr><td colspan="6" class="text-center text-muted-foreground py-4">No upcoming events in the next 30 days</td></tr>';
                    return;
                }

                tbody.innerHTML = upcomingEvents.map(event => {
                    const eventDate = new Date(event.start);
                    const formattedDate = eventDate.toLocaleDateString('en-US', {
                        month: 'short',
                        day: 'numeric',
                        year: 'numeric'
                    });

                    // Priority badge
                    const priorityBadge = this.getPriorityBadge(event.priority);

                    // Status badge
                    const statusBadge = this.getStatusBadge(event.status);

                    // Category badge
                    const categoryColor = this.getCategoryColor(event.eventCategory);

                    return `
                        <tr onclick="window.calendar.showEventDetails(${event.id})" style="cursor: pointer;">
                            <td>${formattedDate}</td>
                            <td>
                                <div class="fw-medium">${this.escapeHtml(event.title)}</div>
                                ${event.description ? `<small class="text-muted-foreground">${this.escapeHtml(event.description.substring(0, 50))}${event.description.length > 50 ? '...' : ''}</small>` : ''}
                            </td>
                            <td><span class="badge" style="background-color: ${categoryColor}; color: white;">${this.escapeHtml(event.eventCategory)}</span></td>
                            <td>${priorityBadge}</td>
                            <td>${statusBadge}</td>
                            <td>${event.assignedTo ? this.escapeHtml(event.assignedTo) : '<span class="text-muted-foreground">Unassigned</span>'}</td>
                        </tr>
                    `;
                }).join('');

                // Update count badge
                const upcomingCount = document.getElementById('upcomingCount');
                if (upcomingCount) {
                    upcomingCount.textContent = upcomingEvents.length;
                }
            } else {
                tbody.innerHTML = '<tr><td colspan="6" class="text-center text-muted-foreground py-4">Failed to load upcoming events</td></tr>';
            }
        } catch (error) {
            console.error('Error loading upcoming events:', error);
            const tbody = document.querySelector('#upcomingEventsTable tbody');
            tbody.innerHTML = '<tr><td colspan="6" class="text-center text-danger py-4">Error loading upcoming events</td></tr>';
        }
    }

    async loadOverdueEvents() {
        try {
            const tbody = document.querySelector('#overdueEventsTable tbody');
            const overdueCard = document.getElementById('overdueEventsCard');

            // Get events from the past up to today
            const now = new Date();
            const pastDate = new Date();
            pastDate.setDate(pastDate.getDate() - 365); // Check last year

            const params = new URLSearchParams({
                start: pastDate.toISOString(),
                end: now.toISOString()
            });

            const response = await fetch(`/Calendar/GetEvents?${params}`);
            const result = await response.json();

            if (result.success && result.events) {
                // Find overdue events (past due date, not completed)
                const overdueEvents = result.events
                    .filter(e => {
                        const eventDate = new Date(e.start);
                        return eventDate < now && !e.isCompleted;
                    })
                    .sort((a, b) => new Date(a.start) - new Date(b.start));

                // Update count badge
                const overdueCount = document.getElementById('overdueCount');
                if (overdueCount) {
                    overdueCount.textContent = overdueEvents.length;
                }

                if (overdueEvents.length === 0) {
                    overdueCard.style.display = 'none';
                    return;
                }

                // Show the overdue card
                overdueCard.style.display = 'block';

                tbody.innerHTML = overdueEvents.map(event => {
                    const eventDate = new Date(event.start);
                    const formattedDate = eventDate.toLocaleDateString('en-US', {
                        month: 'short',
                        day: 'numeric',
                        year: 'numeric'
                    });

                    // Calculate days overdue
                    const daysOverdue = Math.floor((now - eventDate) / (1000 * 60 * 60 * 24));

                    // Priority badge
                    const priorityBadge = this.getPriorityBadge(event.priority);

                    // Category badge
                    const categoryColor = this.getCategoryColor(event.eventCategory);

                    return `
                        <tr onclick="window.calendar.showEventDetails(${event.id})" style="cursor: pointer;" class="table-danger">
                            <td class="fw-medium">${formattedDate}</td>
                            <td><span class="badge bg-danger">${daysOverdue} ${daysOverdue === 1 ? 'day' : 'days'}</span></td>
                            <td>
                                <div class="fw-medium">${this.escapeHtml(event.title)}</div>
                                ${event.description ? `<small class="text-muted-foreground">${this.escapeHtml(event.description.substring(0, 50))}${event.description.length > 50 ? '...' : ''}</small>` : ''}
                            </td>
                            <td><span class="badge" style="background-color: ${categoryColor}; color: white;">${this.escapeHtml(event.eventCategory)}</span></td>
                            <td>${priorityBadge}</td>
                            <td>${event.assignedTo ? this.escapeHtml(event.assignedTo) : '<span class="text-muted-foreground">Unassigned</span>'}</td>
                        </tr>
                    `;
                }).join('');
            } else {
                overdueCard.style.display = 'none';
            }
        } catch (error) {
            console.error('Error loading overdue events:', error);
            const overdueCard = document.getElementById('overdueEventsCard');
            overdueCard.style.display = 'none';
        }
    }

    getPriorityBadge(priority) {
        const badges = {
            'Critical': '<span class="badge bg-danger">Critical</span>',
            'High': '<span class="badge bg-warning text-dark">High</span>',
            'Medium': '<span class="badge bg-info">Medium</span>',
            'Low': '<span class="badge bg-secondary">Low</span>'
        };
        return badges[priority] || '<span class="badge bg-secondary">-</span>';
    }

    getStatusBadge(status) {
        const badges = {
            'Scheduled': '<span class="badge bg-primary">Scheduled</span>',
            'In Progress': '<span class="badge bg-info">In Progress</span>',
            'Completed': '<span class="badge bg-success">Completed</span>',
            'Cancelled': '<span class="badge bg-secondary">Cancelled</span>',
            'Overdue': '<span class="badge bg-danger">Overdue</span>'
        };
        return badges[status] || '<span class="badge bg-secondary">-</span>';
    }

    getCategoryColor(category) {
        return this.categoryColors[category] || '#6b7280';
    }

    showSuccess(message) {
        // Implement toast notification
        alert(message);
    }

    showError(message) {
        // Implement toast notification
        alert('Error: ' + message);
    }
}

// Initialize calendar when DOM is ready
document.addEventListener('DOMContentLoaded', () => {
    window.calendar = new ComplianceCalendar();
});
