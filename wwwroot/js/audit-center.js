// Audit Center JavaScript - Modal and AJAX handling

// Open Create Modal
function openCreateModal(category) {
    $.ajax({
        url: '/AuditCenter/CreateModal',
        type: 'GET',
        data: { category: category },
        success: function (result) {
            $('#modalContainer').html(result);
            const modal = new bootstrap.Modal(document.getElementById('createEventModal'));
            modal.show();

            // Initialize form submission
            $('#createEventForm').off('submit').on('submit', function (e) {
                e.preventDefault();
                submitCreateForm(this);
            });
        },
        error: function () {
            Toast.error('Failed to load create form');
        }
    });
}

// Submit Create Form
function submitCreateForm(form) {
    const formData = $(form).serialize();

    $.ajax({
        url: $(form).attr('action'),
        type: 'POST',
        data: formData,
        success: function (response) {
            if (response.success) {
                Toast.success(response.message);
                bootstrap.Modal.getInstance(document.getElementById('createEventModal')).hide();
                // Reload the page to show the new event
                setTimeout(function() {
                    location.reload();
                }, 500);
            } else {
                Toast.error(response.message || 'Failed to create audit event');
                if (response.errors && response.errors.length > 0) {
                    response.errors.forEach(function(error) {
                        Toast.error(error);
                    });
                }
            }
        },
        error: function () {
            Toast.error('An error occurred while creating the audit event');
        }
    });
}

// Open Details Modal
function openDetailsModal(id) {
    $.ajax({
        url: '/AuditCenter/DetailsModal',
        type: 'GET',
        data: { id: id },
        success: function (result) {
            $('#modalContainer').html(result);
            const modal = new bootstrap.Modal(document.getElementById('detailsEventModal'));
            modal.show();
        },
        error: function () {
            Toast.error('Failed to load event details');
        }
    });
}

// Open Edit Modal
function openEditModal(id) {
    $.ajax({
        url: '/AuditCenter/EditModal',
        type: 'GET',
        data: { id: id },
        success: function (result) {
            $('#modalContainer').html(result);
            const modal = new bootstrap.Modal(document.getElementById('editEventModal'));
            modal.show();

            // Initialize form submission
            $('#editEventForm').off('submit').on('submit', function (e) {
                e.preventDefault();
                submitEditForm(this);
            });
        },
        error: function () {
            Toast.error('Failed to load edit form');
        }
    });
}

// Submit Edit Form
function submitEditForm(form) {
    const formData = $(form).serialize();

    $.ajax({
        url: $(form).attr('action'),
        type: 'POST',
        data: formData,
        success: function (response) {
            if (response.success) {
                Toast.success(response.message);
                bootstrap.Modal.getInstance(document.getElementById('editEventModal')).hide();
                // Reload the page to show the updated event
                setTimeout(function() {
                    location.reload();
                }, 500);
            } else {
                Toast.error(response.message || 'Failed to update audit event');
                if (response.errors && response.errors.length > 0) {
                    response.errors.forEach(function(error) {
                        Toast.error(error);
                    });
                }
            }
        },
        error: function () {
            Toast.error('An error occurred while updating the audit event');
        }
    });
}

// Delete Event
function deleteEvent(id) {
    if (!confirm('Are you sure you want to delete this audit event? This action cannot be undone.')) {
        return;
    }

    // Get anti-forgery token
    const token = $('input[name="__RequestVerificationToken"]').val();

    $.ajax({
        url: '/AuditCenter/Delete/' + id,
        type: 'POST',
        data: {
            __RequestVerificationToken: token
        },
        success: function (response) {
            if (response.success) {
                Toast.success(response.message);
                // Reload the page to update the list
                setTimeout(function() {
                    location.reload();
                }, 500);
            } else {
                Toast.error(response.message || 'Failed to delete audit event');
            }
        },
        error: function () {
            Toast.error('An error occurred while deleting the audit event');
        }
    });
}

// Initialize datetime-local inputs with current time for new events
$(document).ready(function() {
    // Set default datetime for EventDate field when create modal opens
    $(document).on('shown.bs.modal', '#createEventModal', function () {
        const eventDateInput = $('#EventDate');
        if (eventDateInput.length && !eventDateInput.val()) {
            // Set to current date and time in local timezone
            const now = new Date();
            const year = now.getFullYear();
            const month = String(now.getMonth() + 1).padStart(2, '0');
            const day = String(now.getDate()).padStart(2, '0');
            const hours = String(now.getHours()).padStart(2, '0');
            const minutes = String(now.getMinutes()).padStart(2, '0');
            const localDateTime = `${year}-${month}-${day}T${hours}:${minutes}`;
            eventDateInput.val(localDateTime);
        }
    });
});
