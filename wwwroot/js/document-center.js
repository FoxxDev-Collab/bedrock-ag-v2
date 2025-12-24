// Document Center JavaScript

// Upload Document Form Handler
document.getElementById('uploadDocumentForm')?.addEventListener('submit', async function (e) {
    e.preventDefault();

    const form = this;
    const formData = new FormData(form);
    const submitBtn = form.querySelector('button[type="submit"]');
    const originalBtnText = submitBtn.innerHTML;

    // Validate file is selected
    const fileInput = document.getElementById('documentFile');
    if (!fileInput.files || fileInput.files.length === 0) {
        showToast('Please select a file to upload', 'danger');
        return;
    }

    // Validate document title
    const documentTitle = document.getElementById('documentTitle').value.trim();
    if (!documentTitle) {
        showToast('Please provide a document title', 'danger');
        return;
    }

    // Validate document type
    const documentType = document.getElementById('docType').value;
    if (!documentType) {
        showToast('Please select a document type', 'danger');
        return;
    }

    // Disable button and show loading state
    submitBtn.disabled = true;
    submitBtn.innerHTML = '<span class="spinner-border spinner-border-sm me-2"></span>Uploading...';

    try {
        const response = await fetch('/DocumentCenter/CreateDocument', {
            method: 'POST',
            body: formData
        });

        const result = await response.json();

        if (result.success) {
            showToast(result.message || 'Document uploaded successfully', 'success');

            // Close modal
            const uploadModal = bootstrap.Modal.getInstance(document.getElementById('uploadDocumentModal'));
            uploadModal.hide();

            // Reset form
            form.reset();

            // Reload page to show new document
            setTimeout(() => {
                window.location.reload();
            }, 1000);
        } else {
            showToast(result.message || 'Failed to upload document', 'danger');
            submitBtn.disabled = false;
            submitBtn.innerHTML = originalBtnText;
        }
    } catch (error) {
        console.error('Upload error:', error);
        showToast('An error occurred while uploading the document', 'danger');
        submitBtn.disabled = false;
        submitBtn.innerHTML = originalBtnText;
    }
});

// Add Comment Form Handler
document.getElementById('addCommentForm')?.addEventListener('submit', async function (e) {
    e.preventDefault();

    const form = this;
    const formData = new FormData(form);
    const submitBtn = form.querySelector('button[type="submit"]');
    const originalBtnText = submitBtn.innerHTML;

    // Validate comment text
    const commentText = document.getElementById('commentText').value.trim();
    if (!commentText) {
        showToast('Please enter a comment', 'danger');
        return;
    }

    // Disable button and show loading state
    submitBtn.disabled = true;
    submitBtn.innerHTML = '<span class="spinner-border spinner-border-sm me-2"></span>Posting...';

    try {
        const response = await fetch('/DocumentCenter/AddComment', {
            method: 'POST',
            body: formData
        });

        const result = await response.json();

        if (result.success) {
            showToast(result.message || 'Comment posted successfully', 'success');

            // Reset form
            form.reset();

            // Reload page to show new comment
            setTimeout(() => {
                window.location.reload();
            }, 1000);
        } else {
            showToast(result.message || 'Failed to post comment', 'danger');
            submitBtn.disabled = false;
            submitBtn.innerHTML = originalBtnText;
        }
    } catch (error) {
        console.error('Add comment error:', error);
        showToast('An error occurred while posting the comment', 'danger');
        submitBtn.disabled = false;
        submitBtn.innerHTML = originalBtnText;
    }
});

// Conduct Review Form Handler
document.getElementById('conductReviewForm')?.addEventListener('submit', async function (e) {
    e.preventDefault();

    const form = this;
    const formData = new FormData(form);
    const submitBtn = form.querySelector('button[type="submit"]');
    const originalBtnText = submitBtn.innerHTML;

    // Disable button and show loading state
    submitBtn.disabled = true;
    submitBtn.innerHTML = '<span class="spinner-border spinner-border-sm me-2"></span>Submitting...';

    try {
        const response = await fetch('/DocumentCenter/ConductReview', {
            method: 'POST',
            body: formData
        });

        const result = await response.json();

        if (result.success) {
            showToast(result.message || 'Review submitted successfully', 'success');

            // Close modal
            const modalElement = document.getElementById('conductReviewModal');
            const modal = bootstrap.Modal.getInstance(modalElement);
            modal.hide();

            // Reset form
            form.reset();

            // Reload page to show new review
            setTimeout(() => {
                window.location.reload();
            }, 1000);
        } else {
            showToast(result.message || 'Failed to submit review', 'danger');
            submitBtn.disabled = false;
            submitBtn.innerHTML = originalBtnText;
        }
    } catch (error) {
        console.error('Conduct review error:', error);
        showToast('An error occurred while submitting the review', 'danger');
        submitBtn.disabled = false;
        submitBtn.innerHTML = originalBtnText;
    }
});

// Upload New Version Form Handler
document.getElementById('uploadVersionForm')?.addEventListener('submit', async function (e) {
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
        const response = await fetch('/DocumentCenter/UploadNewVersion', {
            method: 'POST',
            body: formData
        });

        const result = await response.json();

        if (result.success) {
            showToast(result.message || 'New version uploaded successfully', 'success');

            // Close modal
            const modalElement = document.getElementById('uploadVersionModal');
            const modal = bootstrap.Modal.getInstance(modalElement);
            modal.hide();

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

// Check Out Document
async function checkOutDocument(documentId, documentTitle) {
    if (!confirm(`Check out "${documentTitle}" for editing?\n\nThis will prevent others from editing this document until you check it back in.`)) {
        return;
    }

    try {
        const formData = new FormData();
        formData.append('id', documentId);
        const token = document.querySelector('input[name="__RequestVerificationToken"]').value;
        formData.append('__RequestVerificationToken', token);

        const response = await fetch('/DocumentCenter/CheckOut', {
            method: 'POST',
            body: formData
        });

        const result = await response.json();

        if (result.success) {
            showToast(result.message || 'Document checked out successfully', 'success');
            setTimeout(() => {
                window.location.reload();
            }, 1000);
        } else {
            showToast(result.message || 'Failed to check out document', 'danger');
        }
    } catch (error) {
        console.error('Check out error:', error);
        showToast('An error occurred while checking out the document', 'danger');
    }
}

// Check In Document
async function checkInDocument(documentId, documentTitle) {
    if (!confirm(`Check in "${documentTitle}"?\n\nThis will allow others to check out and edit this document.`)) {
        return;
    }

    try {
        const formData = new FormData();
        formData.append('id', documentId);
        const token = document.querySelector('input[name="__RequestVerificationToken"]').value;
        formData.append('__RequestVerificationToken', token);

        const response = await fetch('/DocumentCenter/CheckIn', {
            method: 'POST',
            body: formData
        });

        const result = await response.json();

        if (result.success) {
            showToast(result.message || 'Document checked in successfully', 'success');
            setTimeout(() => {
                window.location.reload();
            }, 1000);
        } else {
            showToast(result.message || 'Failed to check in document', 'danger');
        }
    } catch (error) {
        console.error('Check in error:', error);
        showToast('An error occurred while checking in the document', 'danger');
    }
}

// Toast Notification Function (reuse from evidence-locker.js pattern)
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
document.getElementById('documentFile')?.addEventListener('change', function () {
    const fileInput = this;
    const fileName = fileInput.files && fileInput.files.length > 0
        ? fileInput.files[0].name
        : 'No file selected';

    // Create or update file name display
    let fileNameDisplay = document.getElementById('selectedDocFileName');
    if (!fileNameDisplay) {
        fileNameDisplay = document.createElement('small');
        fileNameDisplay.id = 'selectedDocFileName';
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
document.getElementById('uploadDocumentModal')?.addEventListener('hidden.bs.modal', function () {
    const form = document.getElementById('uploadDocumentForm');
    if (form) {
        form.reset();
    }
    const fileNameDisplay = document.getElementById('selectedDocFileName');
    if (fileNameDisplay) {
        fileNameDisplay.remove();
    }
});

// View Switcher for Grid/List
function switchView(view) {
    const gridView = document.getElementById('gridView');
    const listView = document.getElementById('listView');
    const gridBtn = document.getElementById('gridViewBtn');
    const listBtn = document.getElementById('listViewBtn');

    if (view === 'grid') {
        gridView.style.display = 'flex';
        listView.style.display = 'none';
        gridBtn.classList.add('active');
        listBtn.classList.remove('active');
        localStorage.setItem('documentViewPreference', 'grid');
    } else {
        gridView.style.display = 'none';
        listView.style.display = 'block';
        gridBtn.classList.remove('active');
        listBtn.classList.add('active');
        localStorage.setItem('documentViewPreference', 'list');
    }
}

// Restore view preference on load
document.addEventListener('DOMContentLoaded', function() {
    const preference = localStorage.getItem('documentViewPreference') || 'grid';
    if (preference === 'list') {
        switchView('list');
    }
});

// Debug: Log when the script loads
console.log('Document center JS loaded - checking for form...');

// Wait for DOM to be ready
if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', initializeFolderForm);
} else {
    initializeFolderForm();
}

function initializeFolderForm() {
    console.log('Initializing folder form...');
    const form = document.getElementById('createFolderForm');
    console.log('Create folder form element:', form);

    if (!form) {
        console.warn('Create folder form not found!');
        return;
    }

    // Create Folder Form Handler
    form.addEventListener('submit', async function (e) {
        e.preventDefault();
        e.stopPropagation();
        console.log('Create folder form submitted');

        const formData = new FormData(form);
        const submitBtn = form.querySelector('button[type="submit"]');
        const originalBtnText = submitBtn.innerHTML;

        // Validate folder name
        const folderName = document.getElementById('folderName').value.trim();
        if (!folderName) {
            console.log('Folder name validation failed');
            showToast('Please provide a folder name', 'danger');
            return;
        }

        console.log('Creating folder:', folderName);

        // Disable button and show loading state
        submitBtn.disabled = true;
        submitBtn.innerHTML = '<span class="spinner-border spinner-border-sm me-2"></span>Creating...';

        try {
            const response = await fetch('/DocumentCenter/CreateFolder', {
                method: 'POST',
                body: formData
            });

            console.log('Response status:', response.status);
            const result = await response.json();
            console.log('Response result:', result);

            if (result.success) {
                showToast(result.message || 'Folder created successfully', 'success');

                // Close modal
                const modalElement = document.getElementById('createFolderModal');
                const createFolderModal = bootstrap.Modal.getInstance(modalElement);
                if (createFolderModal) {
                    createFolderModal.hide();
                } else {
                    // If instance doesn't exist, create one and hide it
                    const modal = new bootstrap.Modal(modalElement);
                    modal.hide();
                }

                // Reset form
                form.reset();

                // Reload page to show new folder
                setTimeout(() => {
                    window.location.reload();
                }, 1000);
            } else {
                showToast(result.message || 'Failed to create folder', 'danger');
                submitBtn.disabled = false;
                submitBtn.innerHTML = originalBtnText;
            }
        } catch (error) {
            console.error('Create folder error:', error);
            showToast('An error occurred while creating the folder', 'danger');
            submitBtn.disabled = false;
            submitBtn.innerHTML = originalBtnText;
        }
    });

    // Reset create folder form when modal is hidden
    const modal = document.getElementById('createFolderModal');
    if (modal) {
        modal.addEventListener('hidden.bs.modal', function () {
            form.reset();
        });
    }
}
