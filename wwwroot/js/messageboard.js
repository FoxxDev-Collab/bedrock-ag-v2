// Message Board JavaScript - Retro Chat Interface with Channels

document.addEventListener('DOMContentLoaded', function () {
    const messageForm = document.getElementById('messageForm');
    const messageContent = document.getElementById('messageContent');
    const sendBtn = document.getElementById('sendBtn');
    const refreshBtn = document.getElementById('refreshBtn');
    const messagesContainer = document.getElementById('messagesContainer');
    const messagesList = document.getElementById('messagesList');
    const charCount = document.getElementById('charCount');
    const teamId = document.getElementById('teamId').value;
    const channelId = document.getElementById('channelId').value;

    // SignalR Connection Setup
    const connection = new signalR.HubConnectionBuilder()
        .withUrl("/messageHub")
        .withAutomaticReconnect()
        .build();

    // Start SignalR connection and join channel
    async function startSignalRConnection() {
        try {
            await connection.start();
            console.log("SignalR Connected");

            // Join the current channel group
            await connection.invoke("JoinChannel", teamId, channelId);
            console.log(`Joined channel: team_${teamId}_channel_${channelId}`);
        } catch (err) {
            console.error("SignalR Connection Error:", err);
            setTimeout(startSignalRConnection, 5000); // Retry after 5 seconds
        }
    }

    // Handle reconnection
    connection.onreconnected(async () => {
        console.log("SignalR Reconnected");
        await connection.invoke("JoinChannel", teamId, channelId);
    });

    // Listen for new messages
    connection.on("ReceiveMessage", function (message) {
        // Only add message if it doesn't already exist (avoid duplicates)
        const existingMessage = document.querySelector(`[data-message-id="${message.id}"]`);
        if (!existingMessage) {
            addMessageToUI(message);
            scrollToBottom();
        }
    });

    // Listen for message edits
    connection.on("MessageEdited", function (message) {
        updateMessageInUI(message);
    });

    // Listen for message deletions
    connection.on("MessageDeleted", function (data) {
        const messageElement = document.querySelector(`[data-message-id="${data.id}"]`);
        if (messageElement) {
            messageElement.style.opacity = '0';
            setTimeout(() => messageElement.remove(), 300);
        }
    });

    // Listen for new channels
    connection.on("ChannelCreated", function (channel) {
        showToast(`New channel created: #${channel.name}`, 'success');
    });

    // Listen for channel renames
    connection.on("ChannelRenamed", function (data) {
        const channelItem = document.querySelector(`[data-channel-id="${data.id}"]`);
        if (channelItem) {
            const channelNameElement = channelItem.querySelector('.channel-name');
            if (channelNameElement) {
                channelNameElement.textContent = data.name;
            }
            channelItem.dataset.channelName = data.name;
        }
        showToast(`Channel renamed to: #${data.name}`, 'info');
    });

    // Listen for channel deletions
    connection.on("ChannelDeleted", function (data) {
        const channelItem = document.querySelector(`[data-channel-id="${data.id}"]`);
        if (channelItem) {
            channelItem.style.opacity = '0';
            setTimeout(() => channelItem.remove(), 300);
        }
        showToast('Channel has been deleted', 'info');
    });

    // Listen for typing indicators (optional - can be implemented later)
    connection.on("UserTyping", function (userName) {
        // Show typing indicator
        console.log(`${userName} is typing...`);
    });

    connection.on("UserStoppedTyping", function (userName) {
        // Hide typing indicator
        console.log(`${userName} stopped typing`);
    });

    // Start the connection
    startSignalRConnection();

    // Edit Message Modal
    const editMessageModal = new bootstrap.Modal(document.getElementById('editMessageModal'));
    const editMessageForm = document.getElementById('editMessageForm');
    const editMessageContent = document.getElementById('editMessageContent');
    const editMessageId = document.getElementById('editMessageId');
    const saveEditBtn = document.getElementById('saveEditBtn');
    const editCharCount = document.getElementById('editCharCount');

    // Channel Modals
    const addChannelModal = new bootstrap.Modal(document.getElementById('addChannelModal'));
    const addChannelBtn = document.getElementById('addChannelBtn');
    const createChannelBtn = document.getElementById('createChannelBtn');
    const newChannelName = document.getElementById('newChannelName');
    const newChannelDescription = document.getElementById('newChannelDescription');

    const renameChannelModal = new bootstrap.Modal(document.getElementById('renameChannelModal'));
    const renameChannelId = document.getElementById('renameChannelId');
    const renameChannelName = document.getElementById('renameChannelName');
    const saveRenameBtn = document.getElementById('saveRenameBtn');

    // Auto-scroll to bottom on page load
    scrollToBottom();

    // Character counter for message input
    messageContent.addEventListener('input', function () {
        charCount.textContent = this.value.length;
    });

    // Character counter for edit modal
    editMessageContent.addEventListener('input', function () {
        editCharCount.textContent = this.value.length;
    });

    // Handle Enter key to send (Shift+Enter for new line)
    messageContent.addEventListener('keydown', function (e) {
        if (e.key === 'Enter' && !e.shiftKey) {
            e.preventDefault();
            sendBtn.click();
        }
    });

    // Handle message form submission
    messageForm.addEventListener('submit', async function (e) {
        e.preventDefault();

        const content = messageContent.value.trim();
        if (!content) {
            showToast('Please enter a message', 'warning');
            return;
        }

        const messageType = document.getElementById('messageType').value;

        // Disable send button
        sendBtn.disabled = true;
        sendBtn.innerHTML = '<svg class="icon" viewBox="0 0 24 24"><line x1="12" y1="2" x2="12" y2="6"/><line x1="12" y1="18" x2="12" y2="22"/><line x1="4.93" y1="4.93" x2="7.76" y2="7.76"/><line x1="16.24" y1="16.24" x2="19.07" y2="19.07"/><line x1="2" y1="12" x2="6" y2="12"/><line x1="18" y1="12" x2="22" y2="12"/><line x1="4.93" y1="19.07" x2="7.76" y2="16.24"/><line x1="16.24" y1="7.76" x2="19.07" y2="4.93"/></svg> Sending...';

        try {
            const token = document.querySelector('#messageForm input[name="__RequestVerificationToken"]').value;
            const response = await fetch('/MessageBoard/Create', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/x-www-form-urlencoded'
                },
                body: new URLSearchParams({
                    teamId: teamId,
                    channelId: channelId,
                    content: content,
                    messageType: messageType,
                    __RequestVerificationToken: token
                })
            });

            const result = await response.json();

            if (result.success) {
                // Clear form (message will appear via SignalR broadcast)
                messageContent.value = '';
                charCount.textContent = '0';
                document.getElementById('messageType').value = 'Normal';

                // Note: Message will be added to UI via SignalR broadcast
                // This ensures all users (including sender) see messages consistently
            } else {
                showToast(result.message || 'Failed to send message', 'error');
            }
        } catch (error) {
            console.error('Error sending message:', error);
            showToast('An error occurred while sending the message', 'error');
        } finally {
            // Re-enable send button
            sendBtn.disabled = false;
            sendBtn.innerHTML = '<svg class="icon" viewBox="0 0 24 24"><line x1="22" y1="2" x2="11" y2="13"/><polygon points="22 2 15 22 11 13 2 9 22 2"/></svg> Send';
        }
    });

    // Handle refresh button
    refreshBtn.addEventListener('click', function () {
        location.reload();
    });

    // Handle edit message buttons
    document.addEventListener('click', function (e) {
        if (e.target.classList.contains('edit-message-btn') || e.target.closest('.edit-message-btn')) {
            const btn = e.target.classList.contains('edit-message-btn') ? e.target : e.target.closest('.edit-message-btn');
            const messageId = btn.dataset.messageId;
            const content = btn.dataset.content;

            editMessageId.value = messageId;
            editMessageContent.value = content;
            editCharCount.textContent = content.length;

            editMessageModal.show();
        }
    });

    // Handle save edit button
    saveEditBtn.addEventListener('click', async function () {
        const messageId = editMessageId.value;
        const content = editMessageContent.value.trim();

        if (!content) {
            showToast('Message cannot be empty', 'warning');
            return;
        }

        saveEditBtn.disabled = true;
        saveEditBtn.textContent = 'Saving...';

        try {
            const token = document.querySelector('#editMessageForm input[name="__RequestVerificationToken"]').value;
            const response = await fetch('/MessageBoard/Edit', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/x-www-form-urlencoded'
                },
                body: new URLSearchParams({
                    id: messageId,
                    content: content,
                    __RequestVerificationToken: token
                })
            });

            const result = await response.json();

            if (result.success) {
                // Update message in UI
                updateMessageInUI(result.message);

                // Close modal
                editMessageModal.hide();
                showToast('Message updated successfully', 'success');
            } else {
                showToast(result.message || 'Failed to update message', 'error');
            }
        } catch (error) {
            console.error('Error updating message:', error);
            showToast('An error occurred while updating the message', 'error');
        } finally {
            saveEditBtn.disabled = false;
            saveEditBtn.textContent = 'Save Changes';
        }
    });

    // Handle delete message buttons
    document.addEventListener('click', function (e) {
        if (e.target.classList.contains('delete-message-btn') || e.target.closest('.delete-message-btn')) {
            const btn = e.target.classList.contains('delete-message-btn') ? e.target : e.target.closest('.delete-message-btn');
            const messageId = btn.dataset.messageId;

            if (confirm('Are you sure you want to delete this message?')) {
                deleteMessage(messageId);
            }
        }
    });

    // Delete message function
    async function deleteMessage(messageId) {
        try {
            const token = document.querySelector('input[name="__RequestVerificationToken"]').value;
            const response = await fetch('/MessageBoard/Delete', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/x-www-form-urlencoded'
                },
                body: new URLSearchParams({
                    id: messageId,
                    __RequestVerificationToken: token
                })
            });

            const result = await response.json();

            if (result.success) {
                // Remove message from UI
                const messageElement = document.querySelector(`[data-message-id="${messageId}"]`);
                if (messageElement) {
                    messageElement.style.opacity = '0';
                    setTimeout(() => messageElement.remove(), 300);
                }
                showToast('Message deleted successfully', 'success');
            } else {
                showToast(result.message || 'Failed to delete message', 'error');
            }
        } catch (error) {
            console.error('Error deleting message:', error);
            showToast('An error occurred while deleting the message', 'error');
        }
    }

    // Channel Management

    // Add Channel Button
    if (addChannelBtn) {
        addChannelBtn.addEventListener('click', function () {
            newChannelName.value = '';
            newChannelDescription.value = '';
            addChannelModal.show();
        });
    }

    // Create Channel
    if (createChannelBtn) {
        createChannelBtn.addEventListener('click', async function () {
            const name = newChannelName.value.trim();

            if (!name) {
                showToast('Channel name cannot be empty', 'warning');
                return;
            }

            createChannelBtn.disabled = true;
            createChannelBtn.textContent = 'Creating...';

            try {
                const token = document.querySelector('#addChannelForm input[name="__RequestVerificationToken"]').value;
                const response = await fetch('/MessageBoard/CreateChannel', {
                    method: 'POST',
                    headers: {
                        'Content-Type': 'application/x-www-form-urlencoded'
                    },
                    body: new URLSearchParams({
                        teamId: teamId,
                        name: name,
                        description: newChannelDescription.value.trim(),
                        __RequestVerificationToken: token
                    })
                });

                const result = await response.json();

                if (result.success) {
                    addChannelModal.hide();
                    showToast('Channel created successfully', 'success');
                    // Redirect to new channel
                    window.location.href = `/MessageBoard/Index/${teamId}?channelId=${result.channel.id}`;
                } else {
                    showToast(result.message || 'Failed to create channel', 'error');
                }
            } catch (error) {
                console.error('Error creating channel:', error);
                showToast('An error occurred while creating the channel', 'error');
            } finally {
                createChannelBtn.disabled = false;
                createChannelBtn.textContent = 'Create Channel';
            }
        });
    }

    // Rename Channel
    document.addEventListener('click', function (e) {
        if (e.target.classList.contains('rename-channel-btn') || e.target.closest('.rename-channel-btn')) {
            const btn = e.target.classList.contains('rename-channel-btn') ? e.target : e.target.closest('.rename-channel-btn');
            const channelItem = btn.closest('.channel-item');
            const chId = channelItem.dataset.channelId;
            const chName = channelItem.dataset.channelName;

            renameChannelId.value = chId;
            renameChannelName.value = chName;

            renameChannelModal.show();
        }
    });

    // Save Rename
    if (saveRenameBtn) {
        saveRenameBtn.addEventListener('click', async function () {
            const chId = renameChannelId.value;
            const name = renameChannelName.value.trim();

            if (!name) {
                showToast('Channel name cannot be empty', 'warning');
                return;
            }

            saveRenameBtn.disabled = true;
            saveRenameBtn.textContent = 'Renaming...';

            try {
                const token = document.querySelector('#renameChannelForm input[name="__RequestVerificationToken"]').value;
                const response = await fetch('/MessageBoard/RenameChannel', {
                    method: 'POST',
                    headers: {
                        'Content-Type': 'application/x-www-form-urlencoded'
                    },
                    body: new URLSearchParams({
                        id: chId,
                        name: name,
                        __RequestVerificationToken: token
                    })
                });

                const result = await response.json();

                if (result.success) {
                    renameChannelModal.hide();
                    showToast('Channel renamed successfully', 'success');
                    location.reload();
                } else {
                    showToast(result.message || 'Failed to rename channel', 'error');
                }
            } catch (error) {
                console.error('Error renaming channel:', error);
                showToast('An error occurred while renaming the channel', 'error');
            } finally {
                saveRenameBtn.disabled = false;
                saveRenameBtn.textContent = 'Rename Channel';
            }
        });
    }

    // Delete Channel
    document.addEventListener('click', function (e) {
        if (e.target.classList.contains('delete-channel-btn') || e.target.closest('.delete-channel-btn')) {
            const btn = e.target.classList.contains('delete-channel-btn') ? e.target : e.target.closest('.delete-channel-btn');
            const channelItem = btn.closest('.channel-item');
            const chId = channelItem.dataset.channelId;
            const chName = channelItem.dataset.channelName;

            if (confirm(`Are you sure you want to delete #${chName}? All messages in this channel will be hidden.`)) {
                deleteChannel(chId);
            }
        }
    });

    // Delete Channel Function
    async function deleteChannel(chId) {
        try {
            const token = document.querySelector('input[name="__RequestVerificationToken"]').value;
            const response = await fetch('/MessageBoard/DeleteChannel', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/x-www-form-urlencoded'
                },
                body: new URLSearchParams({
                    id: chId,
                    __RequestVerificationToken: token
                })
            });

            const result = await response.json();

            if (result.success) {
                showToast('Channel deleted successfully', 'success');
                // Redirect to General channel
                window.location.href = `/MessageBoard/Index/${teamId}`;
            } else {
                showToast(result.message || 'Failed to delete channel', 'error');
            }
        } catch (error) {
            console.error('Error deleting channel:', error);
            showToast('An error occurred while deleting the channel', 'error');
        }
    }

    // Get message type badge HTML
    function getMessageTypeBadge(type) {
        if (!type || type === 'Normal') {
            return '';
        }

        const badges = {
            'Important': {
                class: 'badge bg-info ms-2',
                icon: '<circle cx="12" cy="12" r="10"/><line x1="12" y1="16" x2="12" y2="12"/><line x1="12" y1="8" x2="12.01" y2="8"/>',
                text: 'Important'
            },
            'Urgent': {
                class: 'badge bg-warning text-dark ms-2',
                icon: '<path d="M10.29 3.86L1.82 18a2 2 0 0 0 1.71 3h16.94a2 2 0 0 0 1.71-3L13.71 3.86a2 2 0 0 0-3.42 0z"/><line x1="12" y1="9" x2="12" y2="13"/><line x1="12" y1="17" x2="12.01" y2="17"/>',
                text: 'Urgent'
            },
            'Critical': {
                class: 'badge bg-danger ms-2',
                icon: '<path d="M10.29 3.86L1.82 18a2 2 0 0 0 1.71 3h16.94a2 2 0 0 0 1.71-3L13.71 3.86a2 2 0 0 0-3.42 0z"/><line x1="12" y1="9" x2="12" y2="13"/><line x1="12" y1="17" x2="12.01" y2="17"/>',
                text: 'Critical'
            }
        };

        const badge = badges[type];
        if (!badge) {
            return '';
        }

        return `
            <span class="${badge.class}">
                <svg class="icon icon-sm" viewBox="0 0 24 24">${badge.icon}</svg>
                ${badge.text}
            </span>
        `;
    }

    // Add message to UI - Terminal Style (Multi-line)
    function addMessageToUI(message) {
        const currentUserId = messagesList.querySelector('[data-user-id]')?.dataset.userId;
        const isCurrentUser = message.userId === currentUserId;

        // Get message type badge
        const messageTypeBadge = getMessageTypeBadge(message.type || 'Normal');

        // Format timestamp to be compact (HH:MM)
        const timestamp = formatTimestamp(message.createdDate);

        const messageHtml = `
            <div class="message-item ${isCurrentUser ? 'message-own' : 'message-other'}"
                 data-message-id="${message.id}"
                 data-user-id="${message.userId}">
                <div class="message-content-wrapper">
                    <div class="message-header-line">
                        <small class="message-timestamp">[${timestamp}]</small>
                        <strong class="message-username">${message.userFirstName} ${message.userLastName}</strong>
                        ${messageTypeBadge}
                    </div>
                    <div class="message-body" data-content="${escapeHtml(message.content)}">${escapeHtml(message.content)}</div>
                    ${isCurrentUser ? `
                    <div class="message-actions">
                        <button class="btn btn-sm btn-link edit-message-btn"
                                data-message-id="${message.id}"
                                data-content="${escapeHtml(message.content)}"
                                title="Edit">
                            <svg class="icon" viewBox="0 0 24 24"><path d="M17 3a2.828 2.828 0 1 1 4 4L7.5 20.5 2 22l1.5-5.5L17 3z"/></svg>
                        </button>
                        <button class="btn btn-sm btn-link text-danger delete-message-btn"
                                data-message-id="${message.id}"
                                title="Delete">
                            <svg class="icon" viewBox="0 0 24 24"><polyline points="3 6 5 6 21 6"/><path d="M19 6v14a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2V6m3 0V4a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2"/></svg>
                        </button>
                    </div>
                    ` : ''}
                </div>
            </div>
        `;

        messagesList.insertAdjacentHTML('beforeend', messageHtml);
    }

    // Format timestamp to compact format (HH:MM)
    function formatTimestamp(dateString) {
        try {
            const date = new Date(dateString);
            const hours = date.getHours().toString().padStart(2, '0');
            const minutes = date.getMinutes().toString().padStart(2, '0');
            return `${hours}:${minutes}`;
        } catch {
            return dateString;
        }
    }

    // Update message in UI
    function updateMessageInUI(message) {
        const messageElement = document.querySelector(`[data-message-id="${message.id}"]`);
        if (messageElement) {
            const bodyElement = messageElement.querySelector('.message-body');
            bodyElement.textContent = message.content;
            bodyElement.dataset.content = message.content;

            // Update edit button data
            const editBtn = messageElement.querySelector('.edit-message-btn');
            if (editBtn) {
                editBtn.dataset.content = message.content;
            }

            // Add edited indicator if not present
            const headerElement = messageElement.querySelector('.message-header');
            if (!headerElement.querySelector('.text-muted')) {
                const timestamp = headerElement.querySelector('.message-timestamp');
                timestamp.innerHTML += ' <span class="text-muted">(edited)</span>';
            }
        }
    }

    // Scroll to bottom
    function scrollToBottom() {
        messagesContainer.scrollTop = messagesContainer.scrollHeight;
    }

    // Show toast notification
    function showToast(message, variant = 'info') {
        if (typeof window.showToast === 'function') {
            window.showToast(message, variant);
        } else {
            alert(message);
        }
    }

    // Escape HTML to prevent XSS
    function escapeHtml(text) {
        const map = {
            '&': '&amp;',
            '<': '&lt;',
            '>': '&gt;',
            '"': '&quot;',
            "'": '&#039;'
        };
        return text.replace(/[&<>"']/g, m => map[m]);
    }
});
