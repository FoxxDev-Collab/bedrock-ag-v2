// Evidence Locker - Artifact Explorer JavaScript

// Upload Form Handler
document.getElementById('uploadForm').addEventListener('submit', async function (e) {
    e.preventDefault();

    const form = this;
    const formData = new FormData(form);
    const submitBtn = form.querySelector('button[type="submit"]');
    const originalBtnText = submitBtn.innerHTML;

    // Validate file is selected
    const fileInput = document.getElementById('file');
    if (!fileInput.files || fileInput.files.length === 0) {
        showToast('Please select a file to upload', 'danger');
        return;
    }

    // Validate description
    const description = document.getElementById('description').value.trim();
    if (!description) {
        showToast('Please provide a description for the file', 'danger');
        return;
    }

    // Disable button and show loading state
    submitBtn.disabled = true;
    submitBtn.innerHTML = '<span class="spinner-border spinner-border-sm me-2"></span>Uploading...';

    try {
        const response = await fetch('/EvidenceLocker/Upload', {
            method: 'POST',
            body: formData
        });

        const result = await response.json();

        if (result.success) {
            showToast(result.message || 'File uploaded successfully', 'success');

            // Close modal
            const uploadModal = bootstrap.Modal.getInstance(document.getElementById('uploadModal'));
            uploadModal.hide();

            // Reset form
            form.reset();

            // Reload page to show new file
            setTimeout(() => {
                window.location.reload();
            }, 1000);
        } else {
            showToast(result.message || 'Failed to upload file', 'danger');
            submitBtn.disabled = false;
            submitBtn.innerHTML = originalBtnText;
        }
    } catch (error) {
        console.error('Upload error:', error);
        showToast('An error occurred while uploading the file', 'danger');
        submitBtn.disabled = false;
        submitBtn.innerHTML = originalBtnText;
    }
});

// View Details Function
async function viewDetails(fileId) {
    try {
        const response = await fetch(`/EvidenceLocker/Details/${fileId}`);

        if (response.ok) {
            const html = await response.text();
            document.getElementById('detailsModalContainer').innerHTML = html;
        } else {
            showToast('Failed to load file details', 'danger');
        }
    } catch (error) {
        console.error('Error loading details:', error);
        showToast('An error occurred while loading file details', 'danger');
    }
}

// Delete File Function
function deleteFile(fileId, fileName) {
    // Set values in delete modal
    document.getElementById('deleteFileId').value = fileId;
    document.getElementById('deleteFileName').textContent = fileName;
    document.getElementById('deleteReason').value = '';

    // Show delete modal
    const deleteModal = new bootstrap.Modal(document.getElementById('deleteModal'));
    deleteModal.show();
}

// Delete Form Handler
document.getElementById('deleteForm').addEventListener('submit', async function (e) {
    e.preventDefault();

    const form = this;
    const formData = new FormData(form);
    const submitBtn = form.querySelector('button[type="submit"]');
    const originalBtnText = submitBtn.innerHTML;

    // Disable button and show loading state
    submitBtn.disabled = true;
    submitBtn.innerHTML = '<span class="spinner-border spinner-border-sm me-2"></span>Deleting...';

    try {
        const response = await fetch('/EvidenceLocker/Delete', {
            method: 'POST',
            body: formData
        });

        const result = await response.json();

        if (result.success) {
            showToast(result.message || 'File deleted successfully', 'success');

            // Close modal
            const deleteModal = bootstrap.Modal.getInstance(document.getElementById('deleteModal'));
            deleteModal.hide();

            // Reload page to reflect deletion
            setTimeout(() => {
                window.location.reload();
            }, 1000);
        } else {
            showToast(result.message || 'Failed to delete file', 'danger');
            submitBtn.disabled = false;
            submitBtn.innerHTML = originalBtnText;
        }
    } catch (error) {
        console.error('Delete error:', error);
        showToast('An error occurred while deleting the file', 'danger');
        submitBtn.disabled = false;
        submitBtn.innerHTML = originalBtnText;
    }
});

// Toast Notification Function (reuse from audit-center.js pattern)
function showToast(message, type = 'info') {
    // Remove any existing toasts
    const existingToast = document.querySelector('.toast-container');
    if (existingToast) {
        existingToast.remove();
    }

    // Create toast container
    const toastContainer = document.createElement('div');
    toastContainer.className = 'toast-container position-fixed top-0 end-0 p-3';
    toastContainer.style.zIndex = '9999';

    // Determine icon and color based on type
    let icon = 'info';
    let bgClass = 'bg-info';

    if (type === 'success') {
        icon = 'check-circle';
        bgClass = 'bg-success';
    } else if (type === 'danger' || type === 'error') {
        icon = 'alert-circle';
        bgClass = 'bg-danger';
    } else if (type === 'warning') {
        icon = 'alert-triangle';
        bgClass = 'bg-warning';
    }

    // Create toast HTML
    toastContainer.innerHTML = `
        <div class="toast align-items-center text-white ${bgClass} border-0" role="alert" aria-live="assertive" aria-atomic="true">
            <div class="d-flex">
                <div class="toast-body">
                    <i data-lucide="${icon}" class="icon icon-sm me-2"></i>
                    ${message}
                </div>
                <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast" aria-label="Close"></button>
            </div>
        </div>
    `;

    // Add to page
    document.body.appendChild(toastContainer);

    // Initialize icons
    if (typeof lucide !== 'undefined') {
        lucide.createIcons();
    }

    // Show toast
    const toastElement = toastContainer.querySelector('.toast');
    const toast = new bootstrap.Toast(toastElement, {
        autohide: true,
        delay: 5000
    });
    toast.show();

    // Remove container after toast is hidden
    toastElement.addEventListener('hidden.bs.toast', () => {
        toastContainer.remove();
    });
}

// File input change handler to show selected file name
document.getElementById('file').addEventListener('change', function () {
    const fileInput = this;
    const fileName = fileInput.files && fileInput.files.length > 0
        ? fileInput.files[0].name
        : 'No file selected';

    // Create or update file name display
    let fileNameDisplay = document.getElementById('selectedFileName');
    if (!fileNameDisplay) {
        fileNameDisplay = document.createElement('small');
        fileNameDisplay.id = 'selectedFileName';
        fileNameDisplay.className = 'text-muted-foreground d-block mt-1';
        fileInput.parentElement.appendChild(fileNameDisplay);
    }

    fileNameDisplay.innerHTML = `<i data-lucide="file" class="icon icon-xs"></i> ${fileName}`;

    // Reinitialize icons
    if (typeof lucide !== 'undefined') {
        lucide.createIcons();
    }
});

// Reset upload form when modal is hidden
document.getElementById('uploadModal').addEventListener('hidden.bs.modal', function () {
    document.getElementById('uploadForm').reset();
    const fileNameDisplay = document.getElementById('selectedFileName');
    if (fileNameDisplay) {
        fileNameDisplay.remove();
    }
});

// ============================================================================
// VERSION MANAGEMENT FUNCTIONS
// ============================================================================

// Open Upload Version Modal
function openUploadVersionModal(fileId) {
    document.getElementById('versionFileId').value = fileId;

    // Show modal
    const uploadVersionModal = new bootstrap.Modal(document.getElementById('uploadVersionModal'));
    uploadVersionModal.show();
}

// Upload New Version Form Handler
document.addEventListener('DOMContentLoaded', function() {
    const uploadVersionForm = document.getElementById('uploadVersionForm');
    if (uploadVersionForm) {
        uploadVersionForm.addEventListener('submit', async function (e) {
            e.preventDefault();

            const form = this;
            const formData = new FormData(form);
            const submitBtn = form.querySelector('button[type="submit"]');
            const originalBtnText = submitBtn.innerHTML;

            // Validate file is selected
            const fileInput = document.getElementById('versionFile');
            if (!fileInput.files || fileInput.files.length === 0) {
                showToast('Please select a file to upload', 'danger');
                return;
            }

            // Disable button and show loading state
            submitBtn.disabled = true;
            submitBtn.innerHTML = '<span class="spinner-border spinner-border-sm me-2"></span>Uploading...';

            try {
                const response = await fetch('/EvidenceLocker/UploadNewVersion', {
                    method: 'POST',
                    body: formData
                });

                const result = await response.json();

                if (result.success) {
                    showToast(result.message || 'New version uploaded successfully', 'success');

                    // Close modal
                    const uploadVersionModal = bootstrap.Modal.getInstance(document.getElementById('uploadVersionModal'));
                    uploadVersionModal.hide();

                    // Reset form
                    form.reset();

                    // Reload page to show new version
                    setTimeout(() => {
                        window.location.reload();
                    }, 1000);
                } else {
                    showToast(result.message || 'Failed to upload new version', 'danger');
                    submitBtn.disabled = false;
                    submitBtn.innerHTML = originalBtnText;
                }
            } catch (error) {
                console.error('Upload version error:', error);
                showToast('An error occurred while uploading the new version', 'danger');
                submitBtn.disabled = false;
                submitBtn.innerHTML = originalBtnText;
            }
        });
    }
});

// Load and Display Version History
async function loadVersionHistory(fileId) {
    try {
        // Toggle visibility of version history container
        const container = document.getElementById('versionHistoryContainer');
        const historyList = document.getElementById('versionHistoryList');

        // If already showing, just toggle collapse
        if (container.classList.contains('show')) {
            container.classList.remove('show');
            return;
        }

        // Show container
        container.classList.add('show');

        // Show loading state
        historyList.innerHTML = `
            <div class="text-center py-3">
                <div class="spinner-border spinner-border-sm" role="status">
                    <span class="visually-hidden">Loading...</span>
                </div>
                <p class="text-muted-foreground mb-0 mt-2">Loading version history...</p>
            </div>
        `;

        // Fetch version history
        const response = await fetch(`/EvidenceLocker/GetVersionHistory/${fileId}`);
        const result = await response.json();

        if (result.success && result.versions && result.versions.length > 0) {
            // Build version history UI
            let html = '<div class="list-group">';

            result.versions.forEach(version => {
                const isCurrent = version.IsCurrent;
                const isDeleted = version.IsDeleted;

                html += `
                    <div class="list-group-item ${isCurrent ? 'border-primary' : ''} ${isDeleted ? 'bg-light text-muted' : ''}">
                        <div class="d-flex justify-content-between align-items-start">
                            <div class="flex-grow-1">
                                <h6 class="mb-1">
                                    <span class="badge ${isCurrent ? 'bg-primary' : 'bg-secondary'}">
                                        Version ${version.VersionNumber}
                                    </span>
                                    ${isCurrent ? '<span class="badge bg-success ms-2">Current</span>' : ''}
                                    ${isDeleted ? '<span class="badge bg-danger ms-2">Deleted</span>' : ''}
                                </h6>
                                <p class="mb-1 small">${version.Description}</p>
                                <div class="small text-muted-foreground">
                                    <i data-lucide="user" class="icon icon-xs"></i> ${version.UploadedBy} &nbsp;
                                    <i data-lucide="calendar" class="icon icon-xs"></i> ${version.UploadedDate} &nbsp;
                                    <i data-lucide="hard-drive" class="icon icon-xs"></i> ${version.FileSizeFormatted} &nbsp;
                                    <i data-lucide="download" class="icon icon-xs"></i> ${version.DownloadCount} downloads
                                </div>
                            </div>
                            ${!isDeleted ? `
                            <div class="ms-3">
                                <a href="/EvidenceLocker/Download/${version.Id}" class="btn btn-sm btn-outline-primary" target="_blank" title="Download this version">
                                    <i data-lucide="download" class="icon icon-xs"></i>
                                </a>
                            </div>
                            ` : ''}
                        </div>
                    </div>
                `;
            });

            html += '</div>';
            historyList.innerHTML = html;

            // Reinitialize Lucide icons
            if (typeof lucide !== 'undefined') {
                lucide.createIcons();
            }
        } else {
            historyList.innerHTML = `
                <div class="text-center py-3">
                    <i data-lucide="inbox" class="icon icon-lg text-muted-foreground"></i>
                    <p class="text-muted-foreground mb-0 mt-2">No version history available</p>
                </div>
            `;

            // Reinitialize Lucide icons
            if (typeof lucide !== 'undefined') {
                lucide.createIcons();
            }
        }
    } catch (error) {
        console.error('Error loading version history:', error);
        showToast('Failed to load version history', 'danger');

        document.getElementById('versionHistoryList').innerHTML = `
            <div class="text-center py-3">
                <i data-lucide="alert-circle" class="icon icon-lg text-danger"></i>
                <p class="text-danger mb-0 mt-2">Failed to load version history</p>
            </div>
        `;

        // Reinitialize Lucide icons
        if (typeof lucide !== 'undefined') {
            lucide.createIcons();
        }
    }
}

// File input change handler for version upload
document.addEventListener('DOMContentLoaded', function() {
    const versionFileInput = document.getElementById('versionFile');
    if (versionFileInput) {
        versionFileInput.addEventListener('change', function () {
            const fileInput = this;
            const fileName = fileInput.files && fileInput.files.length > 0
                ? fileInput.files[0].name
                : 'No file selected';

            // Create or update file name display
            let fileNameDisplay = document.getElementById('selectedVersionFileName');
            if (!fileNameDisplay) {
                fileNameDisplay = document.createElement('small');
                fileNameDisplay.id = 'selectedVersionFileName';
                fileNameDisplay.className = 'text-muted-foreground d-block mt-1';
                fileInput.parentElement.appendChild(fileNameDisplay);
            }

            fileNameDisplay.innerHTML = `<i data-lucide="file" class="icon icon-xs"></i> ${fileName}`;

            // Reinitialize icons
            if (typeof lucide !== 'undefined') {
                lucide.createIcons();
            }
        });
    }

    // Reset version upload form when modal is hidden
    const uploadVersionModal = document.getElementById('uploadVersionModal');
    if (uploadVersionModal) {
        uploadVersionModal.addEventListener('hidden.bs.modal', function () {
            const form = document.getElementById('uploadVersionForm');
            if (form) {
                form.reset();
            }
            const fileNameDisplay = document.getElementById('selectedVersionFileName');
            if (fileNameDisplay) {
                fileNameDisplay.remove();
            }
        });
    }
});
