/**
 * Enhanced Navigation JavaScript
 * Provides active state detection and smooth UX improvements
 */

(function() {
    'use strict';

    // Wait for DOM to be ready
    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', initNavigation);
    } else {
        initNavigation();
    }

    function initNavigation() {
        highlightActiveNavigation();
        enhanceDropdowns();
        addSmoothScrolling();
    }

    /**
     * Highlights the active navigation link based on current URL
     */
    function highlightActiveNavigation() {
        const currentPath = window.location.pathname.toLowerCase();
        const navLinks = document.querySelectorAll('.nav-link, .dropdown-item');

        navLinks.forEach(link => {
            const href = link.getAttribute('href');
            if (!href) return;

            // Normalize the href
            const linkPath = href.toLowerCase();

            // Check if this link matches the current path
            if (currentPath === linkPath ||
                (linkPath !== '/' && currentPath.startsWith(linkPath))) {

                link.classList.add('active');

                // If this is a dropdown item, also mark the parent dropdown as active
                const parentDropdown = link.closest('.dropdown');
                if (parentDropdown) {
                    const dropdownToggle = parentDropdown.querySelector('.dropdown-toggle');
                    if (dropdownToggle) {
                        dropdownToggle.classList.add('active');
                    }
                }
            }
        });

        // Special handling for home page
        if (currentPath === '/' || currentPath === '/home' || currentPath === '/home/index') {
            const homeLink = document.querySelector('.nav-link[href="/"]') ||
                           document.querySelector('.nav-link[href="/Home"]') ||
                           document.querySelector('.nav-link[href="/Home/Index"]');
            if (homeLink) {
                homeLink.classList.add('active');
            }
        }
    }

    /**
     * Enhances dropdown behavior with better UX
     */
    function enhanceDropdowns() {
        const dropdowns = document.querySelectorAll('.dropdown');

        dropdowns.forEach(dropdown => {
            const toggle = dropdown.querySelector('.dropdown-toggle');
            const menu = dropdown.querySelector('.dropdown-menu');

            if (!toggle || !menu) return;

            // Add smooth opening animation
            dropdown.addEventListener('show.bs.dropdown', function() {
                menu.style.opacity = '0';
                menu.style.transform = 'translateY(-10px)';

                requestAnimationFrame(() => {
                    menu.style.transition = 'opacity 0.2s ease, transform 0.2s ease';
                    menu.style.opacity = '1';
                    menu.style.transform = 'translateY(0)';
                });
            });

            // Cleanup on close
            dropdown.addEventListener('hidden.bs.dropdown', function() {
                menu.style.opacity = '';
                menu.style.transform = '';
                menu.style.transition = '';
            });

            // Close dropdown when clicking an item
            const dropdownItems = menu.querySelectorAll('.dropdown-item');
            dropdownItems.forEach(item => {
                item.addEventListener('click', function() {
                    // Let the navigation happen, Bootstrap will close the dropdown
                });
            });
        });
    }

    /**
     * Adds smooth scrolling to anchor links
     */
    function addSmoothScrolling() {
        const anchorLinks = document.querySelectorAll('a[href^="#"]');

        anchorLinks.forEach(link => {
            link.addEventListener('click', function(e) {
                const targetId = this.getAttribute('href');
                if (targetId === '#') return;

                const targetElement = document.querySelector(targetId);
                if (targetElement) {
                    e.preventDefault();
                    targetElement.scrollIntoView({
                        behavior: 'smooth',
                        block: 'start'
                    });

                    // Update URL without jumping
                    if (history.pushState) {
                        history.pushState(null, null, targetId);
                    }
                }
            });
        });
    }

    /**
     * Add active state persistence for SPAs (if needed in future)
     */
    window.updateNavigation = function() {
        // Remove all active classes first
        document.querySelectorAll('.nav-link, .dropdown-item').forEach(link => {
            link.classList.remove('active');
        });

        // Re-apply active states
        highlightActiveNavigation();
    };

    /**
     * Mobile menu enhancements
     */
    const navbarToggler = document.querySelector('.navbar-toggler');
    const navbarCollapse = document.querySelector('.navbar-collapse');

    if (navbarToggler && navbarCollapse) {
        navbarToggler.addEventListener('click', function() {
            // Add animation class
            navbarCollapse.classList.add('animating');

            setTimeout(() => {
                navbarCollapse.classList.remove('animating');
            }, 300);
        });

        // Close mobile menu when clicking outside
        document.addEventListener('click', function(event) {
            const isClickInside = navbarCollapse.contains(event.target) ||
                                navbarToggler.contains(event.target);

            if (!isClickInside && navbarCollapse.classList.contains('show')) {
                navbarToggler.click();
            }
        });

        // Close mobile menu when clicking a nav link
        const mobileNavLinks = navbarCollapse.querySelectorAll('.nav-link, .dropdown-item');
        mobileNavLinks.forEach(link => {
            link.addEventListener('click', function() {
                if (navbarCollapse.classList.contains('show')) {
                    setTimeout(() => {
                        navbarToggler.click();
                    }, 150);
                }
            });
        });
    }

    /**
     * Add loading indicator for navigation
     */
    const allNavLinks = document.querySelectorAll('.nav-link[href], .dropdown-item[href]');
    allNavLinks.forEach(link => {
        link.addEventListener('click', function(e) {
            const href = this.getAttribute('href');

            // Only add loading for internal links that navigate to new pages
            if (href && href.startsWith('/') && !href.startsWith('/#')) {
                // Add a subtle loading indicator
                this.style.opacity = '0.6';
                this.style.pointerEvents = 'none';
            }
        });
    });

})();
