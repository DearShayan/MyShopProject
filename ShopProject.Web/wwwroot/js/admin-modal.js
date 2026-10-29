/**
 * Admin Modal Handler
 * Manages modal dialogs for Edit/Delete actions in admin panel
 */

(function () {
    'use strict';

    // Modal manager object
    const AdminModal = {
        currentModal: null,
        modalOverlay: null,

        /**
         * Initialize modal handlers
         */
        init: function () {
            // Create modal overlay container
            this.createModalContainer();

            // Attach event listeners to action buttons
            this.attachEventListeners();
        },

        /**
         * Create the modal container
         */
        createModalContainer: function () {
            const overlay = document.createElement('div');
            overlay.className = 'admin-modal-overlay';
            overlay.id = 'adminModalOverlay';
            overlay.innerHTML = '<div class="admin-modal" id="adminModal"></div>';
            document.body.appendChild(overlay);

            this.modalOverlay = overlay;

            // Close on overlay click (outside modal)
            overlay.addEventListener('click', (e) => {
                if (e.target === overlay) {
                    this.closeModal();
                }
            });

            // Close on escape key
            document.addEventListener('keydown', (e) => {
                if (e.key === 'Escape' && overlay.classList.contains('active')) {
                    this.closeModal();
                }
            });
        },

        /**
         * Attach event listeners to edit/delete buttons
         */
        attachEventListeners: function () {
            document.addEventListener('click', (e) => {
                const editBtn = e.target.closest('[data-edit-modal]');
                const deleteBtn = e.target.closest('[data-delete-modal]');

                if (editBtn) {
                    e.preventDefault();
                    this.openEditModal(editBtn.href);
                }

                if (deleteBtn) {
                    e.preventDefault();
                    this.openDeleteModal(deleteBtn.href);
                }
            });
        },

        /**
         * Open edit modal
         */
        openEditModal: async function (url) {
            try {
                const response = await fetch(url);
                const html = await response.text();
                this.showModal(html, 'Edit Item');
            } catch (error) {
                console.error('Error loading edit modal:', error);
                alert('Failed to load edit form. Please try again.');
            }
        },

        /**
         * Open delete confirmation modal
         */
        openDeleteModal: async function (url) {
            try {
                const response = await fetch(url);
                const html = await response.text();
                this.showModal(html, 'Confirm Delete');
            } catch (error) {
                console.error('Error loading delete modal:', error);
                alert('Failed to load delete confirmation. Please try again.');
            }
        },

        /**
         * Show modal with content
         */
        showModal: function (content, title = '') {
            const modal = document.getElementById('adminModal');
            modal.innerHTML = `
                <div class="admin-modal-header">
                    <h2>${title}</h2>
                    <button type="button" class="admin-modal-close" aria-label="Close" data-close-modal">
                        <svg viewBox="0 0 24 24" width="20" height="20" fill="currentColor">
                            <path d="M18 6L6 18M6 6l12 12"/>
                        </svg>
                    </button>
                </div>
                <div class="admin-modal-body">
                    ${content}
                </div>
            `;

            // Attach close button handler
            modal.querySelector('[data-close-modal]').addEventListener('click', () => {
                this.closeModal();
            });

            // Show overlay and modal
            this.modalOverlay.classList.add('active');
            this.currentModal = modal;

            // Handle form submission within modal
            const form = modal.querySelector('form');
            if (form) {
                form.addEventListener('submit', (e) => {
                    this.handleFormSubmit(e);
                });
            }
        },

        /**
         * Close modal
         */
        closeModal: function () {
            if (this.modalOverlay) {
                this.modalOverlay.classList.remove('active');
                const modal = document.getElementById('adminModal');
                if (modal) {
                    modal.innerHTML = '';
                }
            }
            this.currentModal = null;
        },

        /**
         * Handle form submission in modal
         */
        handleFormSubmit: async function (e) {
            const form = e.target;
            const url = form.action;
            const method = form.method.toUpperCase();

            try {
                // Show loading state
                const buttons = form.querySelectorAll('button[type="submit"]');
                buttons.forEach(btn => btn.disabled = true);

                const response = await fetch(url, {
                    method: method,
                    body: new FormData(form)
                });

                if (response.ok) {
                    // Reload the current page to show updates
                    window.location.reload();
                } else {
                    // Load error response in modal
                    const errorHtml = await response.text();
                    const modal = document.getElementById('adminModal');
                    modal.querySelector('.admin-modal-body').innerHTML = errorHtml;

                    buttons.forEach(btn => btn.disabled = false);
                }
            } catch (error) {
                console.error('Error submitting form:', error);
                alert('An error occurred. Please try again.');

                const buttons = form.querySelectorAll('button[type="submit"]');
                buttons.forEach(btn => btn.disabled = false);
            }
        }
    };

    // Initialize when DOM is ready
    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', () => AdminModal.init());
    } else {
        AdminModal.init();
    }

    // Expose to global scope for manual usage if needed
    window.AdminModal = AdminModal;
})();
